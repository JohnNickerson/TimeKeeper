using System;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;
using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.PimData.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Search;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using System.Text;

namespace AssimilationSoftware.TimeKeeper.Core
{
    public class ViewModel : INotifyPropertyChanged
    {
        #region Fields
        private TimeLogEntry _model;

        protected DateTime min_date;
        protected DateTime max_date;

        /// <summary>
        /// A raw record of all time in the log.
        /// </summary>
        protected List<TimeLogEntry> _pastEntries;

        protected IPimDataMapper<TimeLogEntry> _mapper;

        /// <summary>
        /// The total time expected to work for each day.
        /// </summary>
        [Obsolete("Use expected hours service.")]
        protected Dictionary<DayOfWeek, TimeSpan> _work_hours;

        protected IExpectedHoursService _expectedHours;

        /// <summary>
        /// Flex hours to add to totals after queries.
        /// </summary>
        protected Dictionary<DayOfWeek, TimeSpan> _flex_time;

        protected string _flex_project;

        protected DateTime? _end_today;

        private TimeSpan _timeWindow = new TimeSpan(14, 0, 0, 0);
        #endregion

        #region Events
        public event PropertyChangedEventHandler PropertyChanged;
        private TimeLogEntry currentPeriod;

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
        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new timesheet for the current week.
        /// </summary>
        public ViewModel(IPimDataMapper<TimeLogEntry> mapper, IExpectedHoursService expectedHours) : this(mapper, DateTime.Today, expectedHours)
        {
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

        /// <summary>
        /// Creates a new timesheet for a week surrounding a given day.
        /// </summary>
        /// <param name="midweek">A date representing the target week.</param>
        public ViewModel(IPimDataMapper<TimeLogEntry> mapper, DateTime midweek, IExpectedHoursService expectedHours)
            : this(mapper, midweek, expectedHours, new float[] { 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0 })
        {
        }

        /// <summary>
        /// Creates a new timesheet for a given week with configurable daily expected hours.
        /// </summary>
        /// <param name="midweek">The date around which the week centres.</param>
        /// <param name="dailyhours">Daily expected working times in decimal hours.</param>
        public ViewModel(IPimDataMapper<TimeLogEntry> mapper, DateTime midweek, IExpectedHoursService expectedHours, params float[] dailyhours)
        {
            _model = new TimeLogEntry();
            _mapper = mapper;
            Date = midweek;

            midweek = midweek.GoBackTo(DayOfWeek.Monday);

            min_date = midweek;
            max_date = midweek.AddDays(6);
            _expectedHours = expectedHours;
            _flex_time = new Dictionary<DayOfWeek, TimeSpan>();
            DayOfWeek[] days = (DayOfWeek[])Enum.GetValues(typeof(DayOfWeek));
            for (int i = 0; i < days.Length; i++)
            {
                _flex_time[days[i]] = new TimeSpan(0);
            }
            _pastEntries = new List<TimeLogEntry>();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Reloads in-memory cache and raises property change events.
        /// </summary>
        public void Refresh()
        {
            _pastEntries = _mapper.LoadAll();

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
            _mapper.Save(_model);
            Refresh();
            _model = new TimeLogEntry { StartTime = EndTime, Client = Client, Billable = Billable, Ticket = Project };
            OnPropertiesChanged("ID", "Date", "StartTime", "EndTime", "Project", "Billable", "Client", "Tags", "Note");
        }

        /// <summary>
        /// Gets the overall total number of productive hours for the week.
        /// </summary>
        /// <returns>The total of all productive time for the week.</returns>
        public TimeSpan GetTotal()
        {
            return (from t in WeekTime select t.Duration).Sum();
        }

        /// <summary>
        /// Gets the total expected work hours for the week.
        /// </summary>
        /// <returns>A Timespan representing the full work week hours.</returns>
        public TimeSpan ExpectedTotal(DateTime start, DateTime end)
        {
            TimeSpan t = new TimeSpan();
            for (var d = start.Date; d <= end.Date; d = d.AddDays(1))
            {
                var xp = _expectedHours.GetExpectedHours(d);
                t = t.Add(xp.HoursToTimeSpan());
            }
            return t;
        }

        /// <summary>
        /// Gets weekly overtime.
        /// </summary>
        /// <returns>Weekly time minus time already worked.</returns>
        public TimeSpan GetRemainingTime()
        {
            // Expected weekly total minus time worked.
            return ExpectedTotal(Date.GoBackTo(DayOfWeek.Sunday), Date.GoForthTo(DayOfWeek.Saturday)) - GetTotal();
        }

        /// <summary>
        /// Gets the individual time worked on a given day for a given project.
        /// </summary>
        /// <param name="day">The day of interest.</param>
        /// <param name="project">The project of interest.</param>
        /// <returns>The time entry for the given day and project, or a zero-length timespan if empty.</returns>
        public TimeSpan GetTime(DayOfWeek day, string project)
        {
            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day && t.Ticket == project select t.Duration;
            if (project == _flex_project)
            {
                return daytime.Sum() + _flex_time[day];
            }
            else
            {
                return daytime.Sum();
            }
        }

        /// <summary>
        /// Gets the total amount of time worked for a given project over the week.
        /// </summary>
        /// <param name="project">The project whose time to get.</param>
        /// <returns>The total amount of time worked on the given project.</returns>
        public TimeSpan GetTotal(string project)
        {
            var projtime = from t in WeekTime where t.Ticket == project select t.Duration;

            return projtime.Sum();
        }

        /// <summary>
        /// Gets the start time for a given day of the week.
        /// </summary>
        /// <param name="day">The day of the week.</param>
        /// <returns>The recorded start time for the given day.</returns>
        public DateTime? GetStartTime(DayOfWeek day)
        {
            var start = from t in _pastEntries
                        where t.StartTime >= min_date
                        && t.EndTime <= max_date
                        && t.StartTime.DayOfWeek == day
                        select t.StartTime;
            if (start.Count() > 0)
            {
                return start.Min();
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Gets the total break time for a given day.
        /// </summary>
        /// <param name="day">The day of the week whose break times to add up.</param>
        /// <returns>Total amount of non-productive time for the given day.</returns>
        public TimeSpan GetBreakTotal(DayOfWeek day)
        {
            TimeSpan total = new TimeSpan(0);

            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day orderby t.StartTime select t;
            for (int i = 0; i < daytime.Count() - 1; i++)
            {
                // If adjacent interval start and end times line up, this will just be zero. 
                // If not, it's unrecorded time - a break - and the difference is added.
                total = total.Add(daytime.ElementAt(i + 1).StartTime - daytime.ElementAt(i).EndTime);
            }

            return total;
        }

        /// <summary>
        /// Load all time from the mapper.
        /// </summary>
        public void LoadTime()
        {
            _pastEntries = _mapper.LoadAll();
        }

        /// <summary>
        /// Records time for today from the last recorded time today up to now.
        /// </summary>
        /// <param name="surplus_proj">The project against which to record the time.</param>
        public void SetCurrentWorkProject(string surplus_proj, bool use_start)
        {
            var lasttime = GetEndTime(DateTime.Today.DayOfWeek).Value + new TimeSpan(0, Lunch, 0);
            // Unpleasant to mess with the raw records this way, but that's what it means.
            currentPeriod = new TimeLogEntry { Ticket = surplus_proj, StartTime = (use_start ? StartDateTime : lasttime), EndTime = DateTime.Now, Client = Client };
            _pastEntries.Add(currentPeriod);
        }

        /// <summary>
        /// Specifies the intended end of today's workday.
        /// </summary>
        /// <param name="hours"></param>
        /// <param name="minutes"></param>
        public void SetTodayEndTime(int hours, int minutes)
        {
            _end_today = DateTime.Today.AddHours(hours).AddMinutes(minutes);
        }

        public DateTime GetProjectedEndTime(DayOfWeek dayOfWeek)
        {
            return GetEndTime(dayOfWeek).Value + GetRemainingTime(dayOfWeek);
        }

        /// <summary>
        /// Gets the total number of productive hours for a day of the week.
        /// </summary>
        /// <param name="day">The day whose total to get.</param>
        /// <returns>The total of productive hours for the given day.</returns>
        public TimeSpan GetTotal(DayOfWeek day)
        {
            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day select t.Duration;
            return daytime.Sum() + _flex_time[day];
        }

        /// <summary>
        /// Gets the amount of overtime worked for a given day.
        /// </summary>
        /// <param name="day">The day of the week to calculate overtime.</param>
        /// <returns>Total work week / 5 - day total.</returns>
        public TimeSpan GetRemainingTime(DayOfWeek day)
        {
            // Expected working time per day minus time worked.
            return _expectedHours.GetExpectedHours(Date, day).HoursToTimeSpan() - GetTotal(day);
        }

        /// <summary>
        /// Gets the end time for a given day of the week.
        /// </summary>
        /// <param name="day">The day of the week.</param>
        /// <returns>The recorded end time for the given day, if any.</returns>
        public DateTime? GetEndTime(DayOfWeek day)
        {
            if (_end_today.HasValue && _end_today.Value.DayOfWeek == day)
            {
                return _end_today;
            }
            else
            {
                var result = from t in _pastEntries
                             where t.StartTime >= min_date
                             && t.EndTime <= max_date
                             && t.EndTime.DayOfWeek == day
                             select t.EndTime;
                if (result.Count() > 0)
                {
                    return result.Max();
                }
                else if (StartDateTime.DayOfWeek == day)
                {
                    return StartDateTime;
                }
                else
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Spreads worked overtime so far 
        /// </summary>
        /// <param name="project">The project code to receive overtime distributions.</param>
        public void DistributeOvertime(string project)
        {
            _flex_project = project;
            ClearFlexTime();

            int daysleft = 0;
            // Subtract count of future days already at quota.
            for (var futureday = Date; futureday <= max_date; futureday = futureday.AddDays(1))
            {
                if (GetRemainingTime(futureday.DayOfWeek).Ticks > 0)
                {
                    daysleft++;
                }
            }

            DateTime from = min_date;
            TimeSpan overtime = new TimeSpan();
            // Gather distributable overtime and count days left.
            // Sometimes there might be a public holiday pre-scheduled.
            while (from < Date)
            {
                // Gather overtime.
                var daily = GetRemainingTime(from.DayOfWeek);
                // Daily remaining time is negative if overtime is positive.
                overtime = overtime.Subtract(daily);
                _flex_time[from.DayOfWeek] = daily;
                from = from.AddDays(1);
            }

            var flextime = new TimeSpan(overtime.Ticks / Math.Max(daysleft, 1));
            while (from.DayOfWeek != DayOfWeek.Saturday)
            {
                // Distribute overtime.
                if (GetRemainingTime(from.DayOfWeek).Ticks > 0 || from.DayOfWeek == Date.DayOfWeek)
                {
                    _flex_time[from.DayOfWeek] = flextime;
                }
                from = from.AddDays(1);
            }
        }

        private void ClearFlexTime()
        {
            foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
            {
                _flex_time[d] = new TimeSpan(0);
            }
        }

        /// <summary>
        /// Generates hash tags for a given client and ticket.
        /// </summary>
        /// <param name="client">The client string.</param>
        /// <param name="ticket">The ticket string.</param>
        /// <returns>A list of hash tags representing parts of the client and ticket.</returns>
        public string GenerateTags()
        {
            string client = Client ?? string.Empty;
            string ticket = Project ?? string.Empty;
            var tagstring = new StringBuilder();
            tagstring.AppendFormat("#{0} ", client.Replace(" ", ""));
            foreach (string otherpart in ticket.Replace("[", "").Split(']', ':', '-'))
            {
                tagstring.AppendFormat("#{0} ", otherpart.Replace(" ", string.Empty));
            }
            return tagstring.ToString().ToLower().Trim();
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
                return this.GenerateTags();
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

        public TimeLogEntry[] WeekTime
        {
            get
            {
                return (from t in _pastEntries where t.StartTime >= min_date && t.EndTime <= max_date select t).ToArray();
            }
        }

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

        /// <summary>
        /// Gets a list of the currently-recorded projects.
        /// </summary>
        public List<String> Projects
        {
            get
            {
                var proj = (from t in WeekTime select t.Ticket).Distinct();
                return proj.ToList();
            }
        }

        public int Lunch { get; set; }
        #endregion

        public ISearchSpecification<TimeLogEntry> SearchSpecification { get; set; }

        public TimeLogEntry[] SearchResults
        {
            get
            {
                if (SearchSpecification == null)
                {
                    SearchSpecification = new TrueSpecification<TimeLogEntry>();
                }
                return _pastEntries.Where(t => SearchSpecification.IsSatisfiedBy(t)).ToArray();
            }
        }
    }

    public struct ProjectTime
    {
        public string Project;
        public TimeSpan Duration;
        public DateTime Date;
    }
}
