using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AssimilationSoftware.PimData;
using AssimilationSoftware.PimData.Model;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    /// <summary>
    /// Stores, sums and manages timesheet data for one week.
    /// </summary>
    public class ViewModel
    {
        #region Variables
        /// <summary>
        /// The day around which the week is centred.
        /// </summary>
        private DateTime _midweek;

        private DateTime min_date;
        private DateTime max_date;

        /// <summary>
        /// The total time expected to work for each day.
        /// </summary>
        private Dictionary<DayOfWeek, TimeSpan> _work_hours;

        /// <summary>
        /// Flex hours to add to totals after queries.
        /// </summary>
        private Dictionary<DayOfWeek, TimeSpan> _flex_time;

        private string _flex_project;

        /// <summary>
        /// A raw record of all time in the log.
        /// </summary>
        private List<TimeLogEntry> _rawtime;

        private DateTime? _end_today;
        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new timesheet for the current week.
        /// </summary>
        public ViewModel()
            : this(DateTime.Today)
        {
        }

        /// <summary>
        /// Creates a new timesheet for a week surrounding a given day.
        /// </summary>
        /// <param name="midweek">A date representing the target week.</param>
        public ViewModel(DateTime midweek)
            : this(midweek, new float[] { 0, 8, 8, 8, 8, 8, 0 })
        {
        }

        /// <summary>
        /// Creates a new timesheet for a given week with configurable daily expected hours.
        /// </summary>
        /// <param name="midweek">The date around which the week centres.</param>
        /// <param name="dailyhours">Daily expected working times in decimal hours.</param>
        public ViewModel(DateTime midweek, params float[] dailyhours)
        {
            _midweek = midweek;
            while (midweek.DayOfWeek != DayOfWeek.Monday)
            {
                midweek = midweek.AddDays(-1);
            }
            min_date = midweek;
            max_date = midweek.AddDays(6);
            _work_hours = new Dictionary<DayOfWeek, TimeSpan>();
            _flex_time = new Dictionary<DayOfWeek, TimeSpan>();
            DayOfWeek[] days = (DayOfWeek[])Enum.GetValues(typeof(DayOfWeek));
            for (int i = 0; i < days.Length; i++)
            {
                if (dailyhours.Length > i)
                {
                    _work_hours[days[i]] = new TimeSpan((int)dailyhours[i], (int)(60 * (dailyhours[i] - ((float)(int)dailyhours[i]))), 0);
                }
                else
                {
                    _work_hours[days[i]] = new TimeSpan(0, 0, 0);
                }
                _flex_time[days[i]] = new TimeSpan(0);
            }
            _rawtime = new List<TimeLogEntry>();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Gets the total expected work hours for the week.
        /// </summary>
        /// <returns>A Timespan representing the full work week hours.</returns>
        public TimeSpan ExpectedTotal()
        {
            TimeSpan t = new TimeSpan();
            foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
            {
                t = t.Add(_work_hours[d]);
            }
            return t;
        }

        /// <summary>
        /// Gets the individual time worked on a given day for a given project.
        /// </summary>
        /// <param name="day">The day of interest.</param>
        /// <param name="project">The project of interest.</param>
        /// <returns>The time entry for the given day and project, or a zero-length timespan if empty.</returns>
        internal TimeSpan GetTime(DayOfWeek day, string project)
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
        internal TimeSpan GetTotal(string project)
        {
            var projtime = from t in WeekTime where t.Ticket == project select t.Duration;

            return projtime.Sum();
        }

        /// <summary>
        /// Gets the total number of productive hours for a day of the week.
        /// </summary>
        /// <param name="day">The day whose total to get.</param>
        /// <returns>The total of productive hours for the given day.</returns>
        internal TimeSpan GetTotal(DayOfWeek day)
        {
            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day select t.Duration;
            return daytime.Sum() + _flex_time[day];
        }

        /// <summary>
        /// Gets the overall total number of productive hours for the week.
        /// </summary>
        /// <returns>The total of all productive time for the week.</returns>
        internal TimeSpan GetTotal()
        {
            return (from t in WeekTime select t.Duration).Sum();
        }

        /// <summary>
        /// Gets the amount of overtime worked for a given day.
        /// </summary>
        /// <param name="day">The day of the week to calculate overtime.</param>
        /// <returns>Total work week / 5 - day total.</returns>
        internal TimeSpan GetRemainingTime(DayOfWeek day)
        {
            // Expected working time per day minus time worked.
            return _work_hours[day] - GetTotal(day);
        }

        /// <summary>
        /// Gets weekly overtime.
        /// </summary>
        /// <returns>Weekly time minus time already worked.</returns>
        internal TimeSpan GetRemainingTime()
        {
            // Expected weekly total minus time worked.
            return ExpectedTotal() - GetTotal();
        }

        /// <summary>
        /// Spreads worked overtime so far 
        /// </summary>
        /// <param name="project">The project code to receive overtime distributions.</param>
        public void DistributeOvertime(string project)
        {
            _flex_project = project;
            DateTime from = min_date;
            TimeSpan overtime = new TimeSpan();
            while (from < _midweek)
            {
                // Gather overtime and negate it.
                var daily = GetRemainingTime(from.DayOfWeek);
                overtime = overtime.Add(daily);
                var endtime = GetEndTime(from.DayOfWeek).Value;
                _flex_time[from.DayOfWeek] = daily;
                from = from.AddDays(1);
            }
            overtime = overtime.Negate();
            int daysleft = (max_date - from).Days - 1;
            var flextime = new TimeSpan(overtime.Ticks / daysleft);
            while (from.DayOfWeek != DayOfWeek.Saturday)
            {
                // Distribute overtime.
                var start = GetEndTime(from.DayOfWeek) ?? from;
                _flex_time[from.DayOfWeek] = flextime;
                from = from.AddDays(1);
            }
        }

        /// <summary>
        /// Sets the expected work hours for a given day.
        /// </summary>
        /// <param name="day">The day of the week whose expected hours to set.</param>
        /// <param name="hours">The time expected for work that day.</param>
        public void SetExpectedHours(DayOfWeek day, TimeSpan hours)
        {
            _work_hours[day] = hours;
        }

        /// <summary>
        /// Gets the start time for a given day of the week.
        /// </summary>
        /// <param name="day">The day of the week.</param>
        /// <returns>The recorded start time for the given day.</returns>
        internal DateTime? GetStartTime(DayOfWeek day)
        {
            var start = from t in _rawtime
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
        /// Gets the end time for a given day of the week.
        /// </summary>
        /// <param name="day">The day of the week.</param>
        /// <returns>The recorded end time for the given day, if any.</returns>
        internal DateTime? GetEndTime(DayOfWeek day)
        {
            if (_end_today.HasValue && _end_today.Value.DayOfWeek == day)
            {
                return _end_today;
            }
            else
            {
                var result = from t in _rawtime
                             where t.StartTime >= min_date
                             && t.EndTime <= max_date
                             && t.EndTime.DayOfWeek == day
                             select t.EndTime;
                if (result.Count() > 0)
                {
                    return result.Max();
                }
                else
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Gets the total break time for a given day.
        /// </summary>
        /// <param name="day">The day of the week whose break times to add up.</param>
        /// <returns>Total amount of non-productive time for the given day.</returns>
        internal TimeSpan GetBreakTotal(DayOfWeek day)
        {
            TimeSpan total = new TimeSpan(0);

            var daytime = from t in WeekTime where t.StartTime.DayOfWeek == day orderby t.StartTime select t;
            for (int i = 0; i < daytime.Count() - 1; i++)
            {
                // If adjacent interval start and end times line up, this will just be zero. 
                // If not, it's unrecorded time - a break - and the difference is added.
                total = total.Add(daytime.ElementAt(i + 1).StartTime - daytime.ElementAt(i).EndTime);
            }

            if (_midweek.DayOfWeek == day)
            {
                total = total.Add(new TimeSpan(0, Lunch, 0));
            }

            return total;
        }

        /// <summary>
        /// Load all time from the mapper.
        /// </summary>
        internal void LoadTime()
        {
            _rawtime = Mapper.LoadAll();
        }

        /// <summary>
        /// Records time for today from the last recorded time today up to now.
        /// </summary>
        /// <param name="surplus_proj">The project against which to record the time.</param>
        internal void SetCurrentWorkProject(string surplus_proj)
        {
            var endtime = GetEndTime(DateTime.Today.DayOfWeek).Value;
            // Only add time if it's more than 5 minutes.
            if (DateTime.Now - endtime > new TimeSpan(0, 5, 0))
            {
                // Unpleasant to mess with the raw records this way, but that's what it means.
                _rawtime.Add(new TimeLogEntry { Ticket = surplus_proj, StartTime = endtime, EndTime = DateTime.Now });
            }
        }

        /// <summary>
        /// Specifies the intended end of today's workday.
        /// </summary>
        /// <param name="hours"></param>
        /// <param name="minutes"></param>
        internal void SetTodayEndTime(int hours, int minutes)
        {
            _end_today = DateTime.Today.AddHours(hours).AddMinutes(minutes);
        }
        #endregion

        #region Properties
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

        public TimeLogEntry[] WeekTime
        {
            get
            {
                return (from t in _rawtime where t.StartTime >= min_date && t.EndTime <= max_date select t).ToArray();
            }
        }

        public PimData.Mappers.TimeLogEntryDiskMapper Mapper { get; set; }

        public int Lunch { get; set; }
        #endregion
    }
}
