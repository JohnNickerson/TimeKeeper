using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Properties;
using AssimilationSoftware.TimeKeeper.Core.Reports;
using AssimilationSoftware.TimeKeeper.Core.Search;

namespace AssimilationSoftware.TimeKeeper.Core
{
    public class ViewModel : INotifyPropertyChanged
    {
        #region Fields
        private TimeLogEntry _model;

        // TODO: Replace with search specification.
        protected DateTime MinDate;
        protected DateTime MaxDate;

        protected IRepository<TimeLogEntry> Repository;

        protected IExpectedHoursService ExpectedHours;

        /// <summary>
        /// Flex hours to add to totals after queries.
        /// </summary>
        protected Dictionary<DayOfWeek, TimeSpan> FlexTime;

        protected string FlexProject;

        protected DateTime? EndToday;

        private TimeSpan _timeWindow = new TimeSpan(14, 0, 0, 0);
        #endregion

        #region Events
        public event PropertyChangedEventHandler PropertyChanged;

        public void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            if (PropertyChanged != null)
            { PropertyChanged(this, e); }
        }

        protected void OnPropertiesChanged(params string[] props)
        {
            foreach (var prop in props)
            {
                OnPropertyChanged(new PropertyChangedEventArgs(prop));
            }
        }
        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new timesheet for the current week.
        /// </summary>
        public ViewModel(IRepository<TimeLogEntry> mapper, IExpectedHoursService expectedHoursService) : this(mapper, DateTime.Today, expectedHoursService)
        {
            Refresh();

            TimeLogEntry lastEntry;
            if (Repository.Items != null && Repository.Items.Any())
            {
                lastEntry = Repository.Items.OrderBy(i => i.StartTime).LastOrDefault();
            }
            else
            {
                lastEntry = new TimeLogEntry { StartTime = DateTime.Now };
            }
            // Set defaults.
            _model.StartTime = lastEntry != null && lastEntry.EndTime.Day == DateTime.Now.Day ? lastEntry.EndTime : DateTime.Now;
        }

        /// <summary>
        /// Creates a new timesheet for a given week with configurable daily expected hours.
        /// </summary>
        /// <param name="repository">A repository for managing data.</param>
        /// <param name="midweek">The date around which the week centres.</param>
        /// <param name="expectedHours">A service giving the expected working hours for a given historical date.</param>
        public ViewModel(IRepository<TimeLogEntry> repository, DateTime midweek, IExpectedHoursService expectedHours)
        {
            _model = new TimeLogEntry { ID = Guid.NewGuid(), Revision = 0 };
            Repository = repository;
            Date = midweek;

            midweek = midweek.GoBackTo(DayOfWeek.Monday);

            MinDate = midweek;
            MaxDate = midweek.AddDays(6);
            ExpectedHours = expectedHours;
            FlexTime = new Dictionary<DayOfWeek, TimeSpan>();
            var days = (DayOfWeek[])Enum.GetValues(typeof(DayOfWeek));
            foreach (var t in days)
            {
                FlexTime[t] = new TimeSpan(0);
            }
            Refresh();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Reloads in-memory cache and raises property change events.
        /// </summary>
        public void Refresh()
        {
            Repository.FindAll();
            OnPropertiesChanged("NoteHistory", "ClientHistory", "ProjectHistory", "WeeklySummary");
        }

        public void SaveEntry(TimeLogEntry model)
        {
            Repository.Update(model);
            Repository.SaveChanges();
            Refresh();
            OnPropertiesChanged("ID", "Date", "StartTime", "EndTime", "Project", "Billable", "Client", "Tags", "Note");
        }

        /// <summary>
        /// Gets the overall total number of productive hours for the week.
        /// </summary>
        /// <returns>The total of all productive time for the week.</returns>
        public TimeSpan GetTotal()
        {
            return (from t in WeekTime select t.Duration()).Sum();
        }

        /// <summary>
        /// Gets the total expected work hours for the week.
        /// </summary>
        /// <returns>A Timespan representing the full work week hours.</returns>
        public TimeSpan ExpectedTotal(DateTime start, DateTime end)
        {
            var t = new TimeSpan();
            for (var d = start.Date; d <= end.Date; d = d.AddDays(1))
            {
                var xp = ExpectedHours.GetExpectedHours(d);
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
            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day && t.Project == project select t.Duration();
            if (project == FlexProject)
            {
                return daytime.Sum() + FlexTime[day];
            }

            return daytime.Sum();
        }

        /// <summary>
        /// Gets the total amount of time worked for a given project over the week.
        /// </summary>
        /// <param name="project">The project whose time to get.</param>
        /// <returns>The total amount of time worked on the given project.</returns>
        public TimeSpan GetTotal(string project)
        {
            var projtime = from t in WeekTime where t.Project == project select t.Duration();

            return projtime.Sum();
        }

        /// <summary>
        /// Gets the start time for a given day of the week.
        /// </summary>
        /// <param name="day">The day of the week.</param>
        /// <returns>The recorded start time for the given day.</returns>
        public DateTime? GetStartTime(DayOfWeek day)
        {
            var start = from t in Repository.Items
                        where t.StartTime >= MinDate
                        && t.EndTime <= MaxDate
                        && t.StartTime.DayOfWeek == day
                        select t.StartTime;
            var times = start as DateTime[] ?? start.ToArray();
            if (!times.Any())
                return null;
            return times.Min();
        }

        /// <summary>
        /// Gets the total break time for a given day.
        /// </summary>
        /// <param name="day">The day of the week whose break times to add up.</param>
        /// <returns>Total amount of non-productive time for the given day.</returns>
        public TimeSpan GetBreakTotal(DayOfWeek day)
        {
            var total = new TimeSpan(0);

            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day orderby t.StartTime select t;
            for (var i = 0; i < daytime.Count() - 1; i++)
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
            Repository.FindAll();
        }

        /// <summary>
        /// Records time for today from the last recorded time today up to now.
        /// </summary>
        /// <param name="surplus_proj">The project against which to record the time.</param>
        [Obsolete("Need a new way to manage a hypothetical entry from last end to now.")]
        public void SetCurrentWorkProject(string surplus_proj, bool use_start)
        {
            //var lasttime = GetEndTime(DateTime.Today.DayOfWeek).Value + new TimeSpan(0, Lunch, 0);
            //new TimeLogEntry { Project = surplus_proj, StartTime = (use_start ? StartDateTime : lasttime), EndTime = DateTime.Now, Client = Client };
            //_pastEntries.Add(currentPeriod);
        }

        /// <summary>
        /// Specifies the intended end of today's workday.
        /// </summary>
        /// <param name="hours"></param>
        /// <param name="minutes"></param>
        public void SetTodayEndTime(int hours, int minutes)
        {
            EndToday = DateTime.Today.AddHours(hours).AddMinutes(minutes);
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
            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day select t.Duration();
            return daytime.Sum() + FlexTime[day];
        }

        /// <summary>
        /// Gets the amount of overtime worked for a given day.
        /// </summary>
        /// <param name="day">The day of the week to calculate overtime.</param>
        /// <returns>Total work week / 5 - day total.</returns>
        public TimeSpan GetRemainingTime(DayOfWeek day)
        {
            // Expected working time per day minus time worked.
            return ExpectedHours.GetExpectedHours(Date, day).HoursToTimeSpan() - GetTotal(day);
        }

        /// <summary>
        /// Gets the end time for a given day of the week.
        /// </summary>
        /// <param name="day">The day of the week.</param>
        /// <returns>The recorded end time for the given day, if any.</returns>
        public DateTime? GetEndTime(DayOfWeek day)
        {
            if (EndToday.HasValue && EndToday.Value.DayOfWeek == day)
            {
                return EndToday;
            }

            var result = from t in Repository.Items
                         where t.StartTime >= MinDate
                               && t.EndTime <= MaxDate
                               && t.EndTime.DayOfWeek == day
                         select t.EndTime;
            if (result.Any())
            {
                return result.Max();
            }

            if (StartDateTime.DayOfWeek == day)
            {
                return StartDateTime;
            }

            return null;
        }

        /// <summary>
        /// Spreads worked overtime so far 
        /// </summary>
        /// <param name="project">The project code to receive overtime distributions.</param>
        public void DistributeOvertime(string project)
        {
            FlexProject = project;
            ClearFlexTime();

            var daysleft = 0;
            // Subtract count of future days already at quota.
            for (var futureday = Date; futureday <= MaxDate; futureday = futureday.AddDays(1))
            {
                if (GetRemainingTime(futureday.DayOfWeek).Ticks > 0)
                {
                    daysleft++;
                }
            }

            var from = MinDate;
            var overtime = new TimeSpan();
            // Gather distributable overtime and count days left.
            // Sometimes there might be a public holiday pre-scheduled.
            while (from < Date)
            {
                // Gather overtime.
                var daily = GetRemainingTime(from.DayOfWeek);
                // Daily remaining time is negative if overtime is positive.
                overtime = overtime.Subtract(daily);
                FlexTime[from.DayOfWeek] = daily;
                from = from.AddDays(1);
            }

            var flextime = new TimeSpan(overtime.Ticks / Math.Max(daysleft, 1));
            while (from.DayOfWeek != DayOfWeek.Saturday)
            {
                // Distribute overtime.
                if (GetRemainingTime(from.DayOfWeek).Ticks > 0 || from.DayOfWeek == Date.DayOfWeek)
                {
                    FlexTime[from.DayOfWeek] = flextime;
                }
                from = from.AddDays(1);
            }
        }

        private void ClearFlexTime()
        {
            foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
            {
                FlexTime[d] = new TimeSpan(0);
            }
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

        public DateTime LastEntryTime
        {
            get
            {
                var recent = Repository.Items.Where(t => t.EndTime < DateTime.Today.AddDays(1))
                    .OrderBy(t => t.EndTime)
                    .LastOrDefault();
                if (recent != null)
                {
                    return recent.EndTime;
                }

                return DateTime.Now;
            }
        }

        public List<string> NoteHistory => (from t in Repository.Items where t.StartTime > DateTime.Today - _timeWindow && !string.IsNullOrWhiteSpace(t.Note) orderby t.Note select t.Note).Distinct().ToList();

        public List<string> ClientHistory => (from t in Repository.Items where t.StartTime > DateTime.Today - _timeWindow && !string.IsNullOrWhiteSpace(t.Client) orderby t.Client select t.Client).Distinct().ToList();

        public List<string> ProjectHistory => (from t in Repository.Items where t.StartTime > DateTime.Today - _timeWindow && !string.IsNullOrWhiteSpace(t.Project) orderby t.Project select t.Project).Distinct().ToList();

        public TimeLogEntry[] WeekTime
        {
            get
            {
                return (from t in Repository.Items where t.StartTime >= MinDate && t.EndTime <= MaxDate select t).ToArray();
            }
        }

        /// <summary>
        /// Gets a list of the currently-recorded projects.
        /// </summary>
        public List<String> Projects
        {
            get
            {
                var proj = (from t in WeekTime select t.Project).Distinct();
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
                return Repository.Items.Where(t => SearchSpecification.IsSatisfiedBy(t)).ToArray();
            }
        }

        public FlexReport GetFlexReport(DateTime? startDay, DateTime endDay)
        {
            var result = new FlexReport(this);
            result.StartDate = startDay ?? Settings.Default.StartDate;
            result.Refresh();

            return result;
        }

        public TimeSpan GetExpectedHours(DateTime startDate, DateTime endDate)
        {
            return new TimeSpan((long)(ExpectedHours.GetExpectedHours(startDate, endDate) * TimeSpan.TicksPerHour));
        }

        public void CommitChanges()
        {
            ((MergeDiskRepository<TimeLogEntry>)Repository).CommitChanges();
        }
    }

    public struct ProjectTime
    {
        public string Project;
        public TimeSpan Duration;
        public DateTime Date;
    }
}
