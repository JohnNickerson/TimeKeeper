using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using AssimilationSoftware.PimData;
using AssimilationSoftware.PimData.Mappers;
using System.IO;
using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.PimData.Interfaces;

namespace AssimilationSoftware.TimeKeeper.Core
{
    public class ViewModel : INotifyPropertyChanged
    {
        private TimeLogEntry _model;

        protected DateTime min_date;
        protected DateTime max_date;

        /// <summary>
        /// A raw record of all time in the log.
        /// </summary>
        protected List<TimeLogEntry> _pastEntries;

        protected IPimDataMapper<TimeLogEntry> _mapper;

        protected WeeklyTimesheet _weeklySummary;
        
        private TimeSpan _timeWindow = new TimeSpan(14, 0, 0, 0);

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

        public ViewModel(IPimDataMapper<TimeLogEntry> mapper)
        {
            _model = new TimeLogEntry();
            _mapper = mapper;

            min_date = LastSaturday( DateTime.Today);
            max_date = ThisFriday( DateTime.Today);

            Refresh();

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

        private DateTime ThisFriday(DateTime startDate)
        {
            var result = startDate.Date;
            while (result.DayOfWeek != DayOfWeek.Friday)
            {
                result = result.AddDays(1);
            }
            return result;
        }

        private DateTime LastSaturday(DateTime startDate)
        {
            var result = startDate.Date;
            while (result.DayOfWeek != DayOfWeek.Saturday)
            {
                result = result.AddDays(-1);
            }
            return result;
        }

        #region Methods
        /// <summary>
        /// Reloads in-memory cache and raises property change events.
        /// </summary>
        public void Refresh()
        {
            _pastEntries = _mapper.LoadAll();

            _weeklySummary = new WeeklyTimesheet(WeekTime);
            //// Filter.
            //var thisweek = from tag in WeekTime
            //               select new
            //               {
            //                   DayOfWeek = tag.StartTime.DayOfWeek,
            //                   Ticket = tag.Ticket,
            //                   Duration = tag.Duration.Ticks
            //               };

            //// Pivot. Sum by day and project.
            //var timesheet = thisweek
            //.GroupBy(c => c.Ticket)
            //.Select(g => new WeeklyRow
            //{
            //    Project = g.Key,
            //    Sunday = new TimeSpan(g.Where(c => c.DayOfWeek == DayOfWeek.Sunday).Sum(c => c.Duration)),
            //    Monday = new TimeSpan(g.Where(c => c.DayOfWeek == DayOfWeek.Monday).Sum(c => c.Duration)),
            //    Tuesday = new TimeSpan(g.Where(c => c.DayOfWeek == DayOfWeek.Tuesday).Sum(c => c.Duration)),
            //    Wednesday = new TimeSpan(g.Where(c => c.DayOfWeek == DayOfWeek.Wednesday).Sum(c => c.Duration)),
            //    Thursday = new TimeSpan(g.Where(c => c.DayOfWeek == DayOfWeek.Thursday).Sum(c => c.Duration)),
            //    Friday = new TimeSpan(g.Where(c => c.DayOfWeek == DayOfWeek.Friday).Sum(c => c.Duration)),
            //    Saturday = new TimeSpan(g.Where(c => c.DayOfWeek == DayOfWeek.Saturday).Sum(c => c.Duration)),
            //});
            //_weeklySummary.ProjectTime.AddRange(timesheet);
            //// Set start and end times.
            //for (var d = min_date; d <= max_date; d = d.AddDays(1))
            //{
            //    _weeklySummary.StartTimes[d.DayOfWeek] = (from i in _pastEntries where i.StartTime.Date == d select i.StartTime).Min();
            //    _weeklySummary.EndTimes[d.DayOfWeek] = (from i in _pastEntries where i.EndTime.Date == d select i.EndTime).Max();
            //}

            OnPropertiesChanged("NoteHistory", "ClientHistory", "ProjectHistory", "WeeklySummary");
        }

        public void SaveEntry()
        {
            TimeLogEntry logentry = new TimeLogEntry();
            logentry.StartTime = this.StartDateTime;
            logentry.EndTime = EndTime;
            logentry.Client = Client;
            logentry.Ticket = Project;
            logentry.Note = Note;
            logentry.Billable = Billable;

            _mapper.Save(logentry);
            Refresh();
        }
        #endregion

        #region Properties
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
            get
            {
                return _model.Ticket;
            }
            set
            {
                _model.Ticket = value;
                var entrylist = (from entry in _pastEntries where entry.Ticket.Equals(value) select entry);
                if (entrylist.Count() > 0)
                {
                    TimeLogEntry t = entrylist.Last();
                    Client = t.Client;
                    Billable = t.Billable;
                }
                OnPropertiesChanged("Project", "Client", "Billable");
            }
        }

        public bool Billable
        {
            get
            {
                return _model.Billable;
            }
            set
            {
                _model.Billable = value;
                OnPropertiesChanged("Billable");
            }
        }

        public string Client
        {
            get
            {
                return _model.Client;
            }
            set
            {
                _model.Client = value;
                OnPropertiesChanged("Client");
            }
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
            get
            {
                return _model.Note;
            }
            set
            {
                _model.Note = value;
                OnPropertiesChanged("Note");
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

        public DateTime LastEntryTime
        {
            get
            {
                var recent = (from t in _pastEntries where t.EndTime < DateTime.Today.AddDays(1) orderby t.EndTime select t.EndTime);
                if (recent.Count() > 0)
                {
                    return recent.Last();
                }
                else
                {
                    return DateTime.Now;
                }
            }
        }

        public List<string> NoteHistory
        {
            get
            {
                return (from t in _pastEntries where t.StartTime > DateTime.Today - _timeWindow orderby t.Note select t.Note).Distinct().ToList();
            }
        }

        public List<string> ClientHistory
        {
            get
            {
                return (from t in _pastEntries where t.StartTime > DateTime.Today - _timeWindow orderby t.Client select t.Client).Distinct().ToList();
            }
        }

        public List<string> ProjectHistory
        {
            get
            {
                return (from t in _pastEntries where t.StartTime > DateTime.Today - _timeWindow orderby t.Ticket select t.Ticket).Distinct().ToList();
            }
        }

        public WeeklyTimesheet WeeklySummary
        {
            get
            {
                return _weeklySummary;
            }
        }

        protected TimeLogEntry[] WeekTime
        {
            get
            {
                return (from t in _pastEntries where t.StartTime >= min_date && t.EndTime <= max_date select t).ToArray();
            }
        }

        #endregion

        public Guid ID
        {
            get
            {
                return _model.ID;
            }
            set
            {
                _model.ID = value;
                OnPropertiesChanged("ID");
            }
        }

        public void FlexTime(string project)
        {
            WeeklySummary.FlexTime(project);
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
