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

        public DateTime StartTime
        {
            get
            {
                return _model.StartTime;
            }
            set
            {
                _model.StartTime = value;
                OnPropertyChanged(new PropertyChangedEventArgs("StartTime"));
                OnPropertyChanged(new PropertyChangedEventArgs("TimeVerbalised"));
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
                _model.EndTime = value;
                OnPropertyChanged(new PropertyChangedEventArgs("EndTime"));
                OnPropertyChanged(new PropertyChangedEventArgs("TimeVerbalised"));
            }
        }

        public string TimeVerbalised
        {
            get
            {
                TimeSpan duration = EndTime - StartTime;
                StringBuilder summary = VerbaliseTimeSpan(duration);
                // Round down to whole minutes before rounding off, just to match Excel's rounding behaviour.
                summary.AppendFormat("({0:0.00})", Math.Round(Math.Floor(duration.TotalMinutes) / 15) / 4.0);
                return summary.ToString();
            }
        }

        /// <summary>
        /// Verbalises a TimeSpan to a human-friendly two-part approximation.
        /// </summary>
        /// <param name="duration">The TimeSpan to verbalise.</param>
        /// <returns>The timespan represented as the two most significant non-zero values of weeks, days, hours, minutes and seconds (eg "6d 3h").</returns>
        private static StringBuilder VerbaliseTimeSpan(TimeSpan duration)
        {
            StringBuilder summary = new StringBuilder();
            if (duration.TotalDays >= 7)
            {
                // wks + days
                summary.AppendFormat("{0}w {1}d ", Math.Floor(duration.TotalDays / 7), duration.Days % 7);
            }
            else if (duration.TotalDays >= 1)
            {
                // days + hrs
                summary.AppendFormat("{0}d {1}h ", Math.Floor(duration.TotalDays), duration.Hours);
            }
            else if (duration.TotalHours >= 1)
            {
                // hours + mins
                summary.AppendFormat("{0}h {1}m ", Math.Floor(duration.TotalHours), duration.Minutes);
            }
            else if (duration.TotalMinutes >= 1)
            {
                // mins + secs
                summary.AppendFormat("{0}m {1}s ", Math.Floor(duration.TotalMinutes), duration.Seconds);
            }
            else
            {
                summary.AppendFormat("{0}s ", Math.Floor(duration.TotalSeconds));
            }
            return summary;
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
