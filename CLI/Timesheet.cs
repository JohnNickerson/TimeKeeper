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
    public class Timesheet
    {
        #region Variables
        /// <summary>
        /// The start date of the week of interest.
        /// </summary>
        private DateTime min_date;

        /// <summary>
        /// The end date of the week of interest.
        /// </summary>
        private DateTime max_date;

        /// <summary>
        /// The day around which the week is centred.
        /// </summary>
        private DateTime _midweek;

        /// <summary>
        /// A nested dictionary to store time for days and projects.
        /// </summary>
        private Dictionary<String, Dictionary<DayOfWeek, TimeSpan>> _times;

        /// <summary>
        /// Minimum (start) times found by day of week.
        /// </summary>
        private Dictionary<DayOfWeek, DateTime> _mintimes;

        /// <summary>
        /// Maximum (end) times found for days of the week.
        /// </summary>
        private Dictionary<DayOfWeek, DateTime> _maxtimes;

        /// <summary>
        /// The total time expected to work for each day.
        /// </summary>
        private Dictionary<DayOfWeek, TimeSpan> _work_hours;
        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new timesheet for the current week.
        /// </summary>
        public Timesheet() : this(DateTime.Today)
        {
        }

        /// <summary>
        /// Creates a new timesheet for a week surrounding a given day.
        /// </summary>
        /// <param name="midweek">A date representing the target week.</param>
        public Timesheet(DateTime midweek) : this(midweek, new float[]{ 0, 8, 8, 8, 8, 8, 0 })
        {
        }

        /// <summary>
        /// Creates a new timesheet for a given week with configurable daily expected hours.
        /// </summary>
        /// <param name="midweek">The date around which the week centres.</param>
        /// <param name="dailyhours">Daily expected working times in decimal hours.</param>
        public Timesheet(DateTime midweek, params float[] dailyhours)
        {
            _midweek = midweek;
            while (midweek.DayOfWeek != DayOfWeek.Monday)
            {
                midweek = midweek.AddDays(-1);
            }
            min_date = midweek;
            max_date = midweek.AddDays(6);
            _times = new Dictionary<string, Dictionary<DayOfWeek, TimeSpan>>();
            _mintimes = new Dictionary<DayOfWeek, DateTime>();
            _maxtimes = new Dictionary<DayOfWeek, DateTime>();
            _work_hours = new Dictionary<DayOfWeek, TimeSpan>();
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
            }
        }
        #endregion

        #region Methods
        /// <summary>
        /// Records time on a given day for a given project.
        /// </summary>
        /// <param name="day">The date on which to record the time.</param>
        /// <param name="project">The project to which the time relates.</param>
        /// <param name="time">The amount of time to record.</param>
        public void AddTime(DateTime day, String project, TimeSpan time)
        {
            if (min_date <= day && day <= max_date)
            {
                // Within range.
                if (!_times.ContainsKey(project))
                {
                    _times.Add(project, new Dictionary<DayOfWeek, TimeSpan>());
                }
                if (!_times[project].ContainsKey(day.DayOfWeek))
                {
                    _times[project].Add(day.DayOfWeek, new TimeSpan(0));
                }
                _times[project][day.DayOfWeek] += time;

                // Start times.
                if (!_mintimes.ContainsKey(day.DayOfWeek))
                {
                    _mintimes[day.DayOfWeek] = DateTime.MaxValue;
                }
                if (_mintimes[day.DayOfWeek] > day && day > day.Date) // Exclude midnight.
                {
                    _mintimes[day.DayOfWeek] = day;
                }

                if (time.Ticks > 0)
                {
                    // End times (dun dun DUN!)
                    if (!_maxtimes.ContainsKey(day.DayOfWeek))
                    {
                        _maxtimes[day.DayOfWeek] = DateTime.MinValue;
                    }
                    if (_maxtimes[day.DayOfWeek] < day)
                    {
                        _maxtimes[day.DayOfWeek] = day;
                    }
                }
            }
        }

        /// <summary>
        /// Records a tagged moment and time span.
        /// </summary>
        /// <param name="tag">The date/time and project tag to record.</param>
        /// <param name="time">The time interval to record.</param>
        public void AddTime(TimeLogEntry tag, TimeSpan time)
        {
            AddTime(tag.EndTime, tag.Ticket, time);
        }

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
            TimeSpan result = new TimeSpan(0);
            if (_times.ContainsKey(project) && _times[project].ContainsKey(day))
            {
                result = _times[project][day];
            }
            return result;
        }

        /// <summary>
        /// Gets the total amount of time worked for a given project over the week.
        /// </summary>
        /// <param name="project">The project whose time to get.</param>
        /// <returns>The total amount of time worked on the given project.</returns>
        internal TimeSpan GetTotal(string project)
        {
            TimeSpan total = new TimeSpan(0);
            if (_times.ContainsKey(project))
            {
                foreach (DayOfWeek day in _times[project].Keys)
                {
                    total += _times[project][day];
                }
            }
            return total;
        }

        /// <summary>
        /// Gets the total number of productive hours for a day of the week.
        /// </summary>
        /// <param name="day">The day whose total to get.</param>
        /// <returns>The total of productive hours for the given day.</returns>
        internal TimeSpan GetTotal(DayOfWeek day)
        {
            TimeSpan total = new TimeSpan(0);
            foreach (string project in _times.Keys)
            {
                if (!project.EndsWith("**") && _times[project].ContainsKey(day))
                {
                    total += _times[project][day];
                }
            }
            return total;
        }

        /// <summary>
        /// Gets the overall total number of productive hours for the week.
        /// </summary>
        /// <returns>The total of all productive time for the week.</returns>
        internal TimeSpan GetTotal()
        {
            TimeSpan total = new TimeSpan(0);
            foreach (string project in _times.Keys)
            {
                if (!project.EndsWith("**"))
                {
                    foreach (DayOfWeek day in _times[project].Keys)
                    {
                        total += _times[project][day];
                    }
                }
            }
            return total;
        }

        /// <summary>
        /// Gets the amount of overtime worked for a given day.
        /// </summary>
        /// <param name="day">The day of the week to calculate overtime.</param>
        /// <returns>Total work week / 5 - day total.</returns>
        internal TimeSpan GetOvertime(DayOfWeek day)
        {
            // Expected working time per day minus time worked.
            return _work_hours[day] - GetTotal(day);
        }

        /// <summary>
        /// Gets weekly overtime.
        /// </summary>
        /// <returns>Weekly time minus time already worked.</returns>
        internal TimeSpan GetOvertime()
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
            DateTime from = min_date;
            TimeSpan overtime = new TimeSpan();
            while (from < _midweek)
            {
                // Gather overtime and negate it.
                overtime = overtime.Add(GetOvertime(from.DayOfWeek));
                AddTime(from, project, GetOvertime(from.DayOfWeek));
                from = from.AddDays(1);
            }
            overtime = overtime.Negate();
            int daysleft = (max_date - from).Days - 1;
            while (from.DayOfWeek != DayOfWeek.Saturday)
            {
                // Distribute overtime.
                AddTime(from, project, new TimeSpan(overtime.Ticks / daysleft));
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
            if (_mintimes.ContainsKey(day))
            {
                return _mintimes[day];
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
            if (_maxtimes.ContainsKey(day))
            {
                return _maxtimes[day];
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
        internal TimeSpan GetBreakTotal(DayOfWeek day)
        {
            TimeSpan total = new TimeSpan(0);
            foreach (string project in _times.Keys)
            {
                if (project.EndsWith("**") && _times[project].ContainsKey(day))
                {
                    total += _times[project][day];
                }
            }
            return total;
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
                List<String> result = new List<string>();
                foreach (string project in _times.Keys)
                {
                    result.Add(project);
                }
                return result;
            }
        }
        #endregion
    }
}
