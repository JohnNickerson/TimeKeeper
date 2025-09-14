using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;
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

        protected DateTime? EndToday;

        private TimeSpan _timeWindow = new TimeSpan(14, 0, 0, 0);
        #endregion

        #region Events
        public event PropertyChangedEventHandler PropertyChanged;

        public void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            PropertyChanged?.Invoke(this, e);

            // TODO: Dependent properties.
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
        }

        /// <summary>
        /// Creates a new timesheet for a given week with configurable daily expected hours.
        /// </summary>
        /// <param name="repository">A repository for managing data.</param>
        /// <param name="midweek">The date around which the week centres.</param>
        /// <param name="expectedHours">A service giving the expected working hours for a given historical date.</param>
        public ViewModel(IRepository<TimeLogEntry> repository, DateTime midweek, IExpectedHoursService expectedHours)
        {
            // TODO: Remove the "midweek" value entirely. It's too stateful.
            _model = new TimeLogEntry { ID = Guid.NewGuid(), RevisionGuid = Guid.NewGuid() };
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
            ExpectedHours.Refresh();
            OnPropertiesChanged(nameof(NoteHistory), nameof(ClientHistory), nameof(ProjectHistory));
        }

        public void SaveEntry(TimeLogEntry model)
        {
            Repository.Create(model);
            Repository.SaveChanges();
            Refresh();
            OnPropertiesChanged("Date", "StartTime", "EndTime", "Project", "Billable", "Client", "Tags", "Note");
        }

        /// <summary>
        /// Gets the overall total number of productive hours for the week.
        /// </summary>
        /// <returns>The total of all productive time for the week.</returns>
        public TimeSpan GetTotal()
        {
            return WeekTime.Select(t => t.Duration()).Sum();
        }

        /// <summary>
        /// Gets weekly overtime.
        /// </summary>
        /// <returns>Weekly time minus time already worked.</returns>
        public TimeSpan GetRemainingTime()
        {
            // Expected weekly total minus time worked.
            return GetExpectedHours(Date.GoBackTo(DayOfWeek.Sunday), Date.GoForthTo(DayOfWeek.Saturday)) - GetTotal();
        }

        /// <summary>
        /// Gets the individual time worked on a given day for a given project.
        /// </summary>
        /// <param name="day">The day of interest.</param>
        /// <param name="project">The project of interest.</param>
        /// <param name="flexProject">The project, if any, that is being used for flex time.</param>
        /// <returns>The time entry for the given day and project, or a zero-length timespan if empty.</returns>
        [Obsolete]
        public TimeSpan GetTime(DayOfWeek day, string project, string flexProject = null)
        {
            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day && t.Project == project select t.Duration();
            if (project == flexProject)
            {
                return daytime.Sum() + FlexTime[day];
            }

            return daytime.Sum();
        }

        public TimeSpan GetTime(DateTime date, string project, string flexProject = null)
        {
            var daytime = from t in WeekTime where t.StartTime.Date == date.Date && t.Project == project select t.Duration();
            if (project == flexProject)
            {
                return daytime.Sum() + FlexTime[date.DayOfWeek];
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
            var projTime = from t in WeekTime where t.Project == project select t.Duration();

            return projTime.Sum();
        }

        /// <summary>
        /// Gets the start time for a given date.
        /// </summary>
        /// <param name="date">The target day.</param>
        /// <returns>The recorded start time for the given day.</returns>
        public DateTime? GetStartTime(DateTime date)
        {
            var start = from t in Repository.Items
                        where t.StartTime >= MinDate
                        && t.EndTime <= MaxDate
                        && t.StartTime.Date == date.Date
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
        [Obsolete]
        public TimeSpan GetBreakTotal(DayOfWeek day)
        {
            var total = new TimeSpan(0);

            var daytime = WeekTime.Where(t => t.StartTime.DayOfWeek == day).OrderBy(t => t.StartTime).ToArray();
            for (var i = 0; i < daytime.Length - 1; i++)
            {
                // If adjacent interval start and end times line up, this will just be zero. 
                // If not, it's unrecorded time - a break - and the difference is added.
                total = total.Add(daytime[i + 1].StartTime - daytime[i].EndTime);
            }

            return total;
        }

        public TimeSpan GetBreakTotal(DateTime date)
        {
            var total = new TimeSpan(0);

            var daytime = WeekTime.Where(t => t.StartTime.Date == date.Date).OrderBy(t => t.StartTime).ToArray();
            for (var i = 0; i < daytime.Length - 1; i++)
            {
                // If adjacent interval start and end times line up, this will just be zero. 
                // If not, it's unrecorded time - a break - and the difference is added.
                total = total.Add(daytime[i + 1].StartTime - daytime[i].EndTime);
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
        /// Specifies the intended end of today's workday.
        /// </summary>
        /// <param name="hours"></param>
        /// <param name="minutes"></param>
        public void SetTodayEndTime(int hours, int minutes)
        {
            EndToday = DateTime.Today.AddHours(hours).AddMinutes(minutes);
        }

        public DateTime GetProjectedEndTime(DateTime date)
        {
            var endTime = GetEndTime(date);
            if (endTime != null)
            {
                return endTime.Value + GetRemainingTime(date);
            }

            return DateTime.Today + GetRemainingTime(date);
        }

        /// <summary>
        /// Gets the total number of productive hours for a day of the week.
        /// </summary>
        /// <param name="day">The day whose total to get.</param>
        /// <returns>The total of productive hours for the given day.</returns>
        [Obsolete]
        public TimeSpan GetTotal(DayOfWeek day)
        {
            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day select t.Duration();
            return daytime.Sum() + FlexTime[day];
        }

        public TimeSpan GetTotal(DateTime date)
        {
            var daytime = from t in WeekTime where t.StartTime.Date == date.Date select t.Duration();
            return daytime.Sum() + FlexTime[date.DayOfWeek];
        }

        /// <summary>
        /// Gets the amount of overtime worked for a given day.
        /// </summary>
        /// <param name="day">The day of the week to calculate overtime.</param>
        /// <returns>Total work week / 5 - day total.</returns>
        public TimeSpan GetRemainingTime(DateTime date)
        {
            // Expected working time per day minus time worked.
            return TimeSpan.FromHours((double)ExpectedHours.GetExpectedHours(date)) - GetTotal(date);
        }

        [Obsolete]
        public TimeSpan GetExpectedHours(DayOfWeek day)
        {
            return TimeSpan.FromHours((double)ExpectedHours.GetExpectedHours(Date, day));
        }

        public TimeSpan GetExpectedHours(DateTime date)
        {
            return TimeSpan.FromHours((double)ExpectedHours.GetExpectedHours(date));
        }

        public bool GetExpectedWfh(DateTime date)
        {
            return ExpectedHours.GetExpectedWfh(date);
        }

        public Holiday GetHoliday(DateTime date)
        {
            return ExpectedHours.GetHoliday(date);
        }

        /// <summary>
        /// Gets the end time for a given date.
        /// </summary>
        /// <param name="date">The target date.</param>
        /// <returns>The recorded end time for the given day, if any.</returns>
        public DateTime? GetEndTime(DateTime date)
        {
            if (EndToday.HasValue && EndToday.Value.Date == date.Date)
            {
                return EndToday;
            }

            var result = Repository.Items
                .Where(t => t.StartTime >= MinDate && t.EndTime <= MaxDate && t.EndTime.Date == date.Date)
                .Select(t => t.EndTime).ToList();
            if (result.Any())
            {
                return result.Max();
            }

            if (StartDateTime.Date == date.Date)
            {
                return StartDateTime;
            }

            return null;
        }

        /// <summary>
        /// Spreads worked overtime so far 
        /// </summary>
        [Obsolete("This should be a query function.")]
        public void DistributeOvertime()
        {
            ClearFlexTime();

            var daysLeft = 0;
            // Subtract count of future days already at quota.
            for (var futureDay = Date; futureDay <= MaxDate; futureDay = futureDay.AddDays(1))
            {
                if (GetRemainingTime(futureDay).Ticks > 0)
                {
                    daysLeft++;
                }
            }

            var from = MinDate;
            var overtime = new TimeSpan();
            // Gather distributable overtime and count days left.
            // Sometimes there might be a public holiday pre-scheduled.
            while (from < Date)
            {
                // Gather overtime.
                var daily = GetRemainingTime(from);
                // Daily remaining time is negative if overtime is positive.
                overtime = overtime.Subtract(daily);
                FlexTime[from.DayOfWeek] = daily;
                from = from.AddDays(1);
            }

            var flextime = new TimeSpan(overtime.Ticks / Math.Max(daysLeft, 1));
            while (from.DayOfWeek != DayOfWeek.Saturday)
            {
                // Distribute overtime.
                if (GetRemainingTime(from).Ticks > 0 || from.DayOfWeek == Date.DayOfWeek)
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

        public void AddHoliday(string name, DateTime date, decimal workHours, bool wfh)
        {
            ExpectedHours.SetExpectedHoursOverride(name, date, workHours, wfh);
        }

        public FlexReport GetFlexReport(DateTime startDay, DateTime endDay)
        {
            var result = new FlexReport(this)
            {
                StartDate = startDay
            };
            result.Refresh();

            return result;
        }

        public TimeSpan GetExpectedHours(DateTime startDate, DateTime endDate)
        {
            return new TimeSpan((long)(ExpectedHours.GetExpectedHours(startDate, endDate) * TimeSpan.TicksPerHour));
        }

        public int CommitChanges()
        {
            return ((MergeDiskRepository<TimeLogEntry>)Repository).CommitChanges();
        }

        public string GetClientForProject(string project)
        {
            return Repository.Items.LastOrDefault(t => t.Project == project)?.Client;
        }

        public string GetProjectForNote(string note)
        {
            return Repository.Items.LastOrDefault(n => n.Note == note)?.Project;
        }

        public IEnumerable<TimeLogEntry> Find(Func<TimeLogEntry, bool> func)
        {
            return Repository.Items.Where(func);
        }

        public IEnumerable<Holiday> GetHolidays(DateTime minDate, DateTime maxDate)
        {
            return ExpectedHours.GetHolidays(minDate, maxDate);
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

        public IEnumerable<string> AllProjectHistory => (from t in Repository.Items where !string.IsNullOrWhiteSpace(t.Project) select t.Project).Distinct();

        public TimeLogEntry[] WeekTime => Repository.Items.Where(t => t.StartTime >= MinDate.Date && t.EndTime <= MaxDate.Date).ToArray();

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

        #endregion
    }
}
