using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using AssimilationSoftware.PimData;
using AssimilationSoftware.TimeKeeper.Properties;
using AssimilationSoftware.PimData.Mappers;

namespace AssimilationSoftware.TimeKeeper
{
    public class ViewModel : INotifyPropertyChanged
    {
        private TimeLogEntry _model;
        private List<TimeLogEntry> _pastEntries;
        private TimeLogEntryDiskMapper _mapper;

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            if (PropertyChanged != null)
            { PropertyChanged(this, e); }
        }

        private void OnPropertiesChanged(params string[] props)
        {
            foreach (string prop in props)
            {
                OnPropertyChanged(new PropertyChangedEventArgs(prop));
            }
        }

        public ViewModel()
        {
            _model = new TimeLogEntry();
            _mapper = new TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName);
            try
            {
                _pastEntries = _mapper.Deserialise();
            }
            catch { }
            TimeLogEntry lastentry;
            if (_pastEntries != null && _pastEntries.Count > 0)
            {
                lastentry = (from e in _pastEntries orderby e.StartTime descending select e).Last();
            }
            else
            {
                lastentry = new TimeLogEntry { StartTime = DateTime.Now };
            }
            // Set defaults.
            if (lastentry.EndTime.Day == DateTime.Now.Day)
            {
                _model.StartTime = lastentry.EndTime;
            }
            else
            {
                _model.StartTime = DateTime.Now;
            }
        }

        public DateTime Date
        {
            get
            {
                return _model.StartTime.Date;
            }
            set
            {
                _model.StartTime = new DateTime(value.Year, value.Month, value.Day, _model.StartTime.Hour, _model.StartTime.Minute, _model.StartTime.Second);
                _model.EndTime = new DateTime(value.Year, value.Month, value.Day, _model.EndTime.Hour, _model.EndTime.Minute, _model.EndTime.Second);
                OnPropertiesChanged("Date", "StartDateTime");
            }
        }

        public DateTime StartTime
        {
            get
            {
                return _model.StartTime;
            }
            set
            {
                _model.StartTime = new DateTime(Date.Year, Date.Month, Date.Day, value.Hour, value.Minute, value.Second);
                OnPropertiesChanged("StartTime", "Interval", "StartDateTime");
            }
        }

        public DateTime StartDateTime
        {
            get
            {
                return _model.StartTime;
            }
            set
            {
                _model.StartTime = value;
                OnPropertiesChanged("Date", "StartTime", "StartDateTime", "Interval");
            }
        }

        public DateTime EndTime
        {
            get
            {
                return _model.EndTime;
            }
            set
            {
                _model.EndTime = new DateTime(Date.Year, Date.Month, Date.Day, value.Hour, value.Minute, value.Second);
                OnPropertiesChanged("EndTime", "Interval");
            }
        }

        public TimeSpan Interval
        {
            get
            {
                TimeSpan duration = EndTime - StartTime;
                return duration;
            }
        }

        public string Project
        {
            get;
            set;
        }

        public bool Billable
        {
            get;
            set;
        }

        public string Client
        {
            get;
            set;
        }

        public string Tags
        {
            get
            {
                return TimeLogEntry.GenerateTags(Client ?? string.Empty, Project ?? string.Empty);
            }
        }

        public string Note
        {
            get;
            set;
        }

        public IEnumerable<ProjectTime> ThisWeekSummary
        {
            get
            {
                DateTime sunday = DateTime.Today;
                while (sunday.DayOfWeek != DayOfWeek.Sunday)
                {
                    sunday = sunday.AddDays(-1);
                }
                DateTime saturday = sunday.AddDays(6);

                var thisweek = from tag in _pastEntries
                               where sunday <= tag.StartTime && tag.StartTime <= saturday // This week.
                               where !tag.Note.EndsWith("**") && tag.Duration.Ticks > 0 // Exclude breaks and zero-duration items.
                               select new
                               {
                                   Date = tag.StartTime.Date,
                                   Ticket = tag.Ticket,
                                   Duration = tag.Duration
                               };

                // Pivot. Sum by day and project.
                var timesheet = thisweek
                .GroupBy(c => c.Ticket)
                .Select(g => new ProjectTime
                (
                    g.Key,
                    new TimeSpan(g.Where(c => c.Date.DayOfWeek == DayOfWeek.Sunday).Sum(c => c.Duration.Ticks)),
                    new TimeSpan(g.Where(c => c.Date.DayOfWeek == DayOfWeek.Monday).Sum(c => c.Duration.Ticks)),
                    new TimeSpan(g.Where(c => c.Date.DayOfWeek == DayOfWeek.Tuesday).Sum(c => c.Duration.Ticks)),
                    new TimeSpan(g.Where(c => c.Date.DayOfWeek == DayOfWeek.Wednesday).Sum(c => c.Duration.Ticks)),
                    new TimeSpan(g.Where(c => c.Date.DayOfWeek == DayOfWeek.Thursday).Sum(c => c.Duration.Ticks)),
                    new TimeSpan(g.Where(c => c.Date.DayOfWeek == DayOfWeek.Friday).Sum(c => c.Duration.Ticks)),
                    new TimeSpan(g.Where(c => c.Date.DayOfWeek == DayOfWeek.Saturday).Sum(c => c.Duration.Ticks)),
                    new TimeSpan(g.Sum(c => c.Duration.Ticks))
                ));

                return timesheet;
            }
        }

        public int WindowSizeWidth
        {
            get
            {
                return Settings.Default.WindowSize.Width;
            }
            set
            {
                Settings.Default.WindowSize = new System.Drawing.Size(value, 0);
            }
        }

        public int WindowLocationX
        {
            get
            {
                return Settings.Default.WindowLocation.X;
            }
            set
            {
                Settings.Default.WindowLocation = new System.Drawing.Point(value, Settings.Default.WindowLocation.Y);
            }
        }

        public int WindowLocationY
        {
            get
            {
                return Settings.Default.WindowLocation.Y;
            }
            set
            {
                Settings.Default.WindowLocation = new System.Drawing.Point(Settings.Default.WindowLocation.X, value);
            }
        }
    }

    public struct ProjectTime
    {
        public string project;
        public TimeSpan sunday;
        public TimeSpan monday;
        public TimeSpan tuesday;
        public TimeSpan wednesday;
        public TimeSpan thursday;
        public TimeSpan friday;
        public TimeSpan saturday;
        public TimeSpan total;

        public ProjectTime(string project, TimeSpan sunday, TimeSpan monday, TimeSpan tuesday, TimeSpan wednesday, TimeSpan thursday, TimeSpan friday, TimeSpan saturday, TimeSpan total)
        {
            // TODO: Complete member initialization
            this.project = project;
            this.sunday = sunday;
            this.monday = monday;
            this.tuesday = tuesday;
            this.wednesday = wednesday;
            this.thursday = thursday;
            this.friday = friday;
            this.saturday = saturday;
            this.total = total;
        }
    }
}
