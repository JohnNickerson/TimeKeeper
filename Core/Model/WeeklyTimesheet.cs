using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    [Obsolete("Merge into WeeklyQuery.")]
    public class WeeklyTimesheet
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        public List<DayTimes> DayTimes { get; set; }
        
        public List<ProjectTime> ProjectTimes { get; set; }

        [Obsolete("Use expected time service.")]
        public Dictionary<DayOfWeek, TimeSpan> RequiredTime { get; set; }

        public WeeklyTimesheet()
        {
            DayTimes = new List<DayTimes>();
            ProjectTimes = new List<ProjectTime>();
            RequiredTime = new Dictionary<DayOfWeek, TimeSpan>();
            RequiredTime[DayOfWeek.Sunday] = new TimeSpan(0, 0, 0);
            RequiredTime[DayOfWeek.Monday] = new TimeSpan(7, 30, 0);
            RequiredTime[DayOfWeek.Tuesday] = new TimeSpan(7, 30, 0);
            RequiredTime[DayOfWeek.Wednesday] = new TimeSpan(7, 30, 0);
            RequiredTime[DayOfWeek.Thursday] = new TimeSpan(7, 30, 0);
            RequiredTime[DayOfWeek.Friday] = new TimeSpan(7, 30, 0);
            RequiredTime[DayOfWeek.Saturday] = new TimeSpan(0, 0, 0);
        }

        public WeeklyTimesheet(TimeLogEntry[] WeekTime) : this()
        {
            ProjectTimes = WeekTime.GroupBy(i => new { i.Project, i.StartTime.Date }).Select(g => new ProjectTime { Project = g.Key.Project, Date = g.Key.Date, Duration = new TimeSpan(g.Sum(i => i.Duration().Ticks)) }).ToList();
            DayTimes = WeekTime.GroupBy(i => i.StartTime.Date).Select(g => new DayTimes{ Date = g.Key, StartTime = g.Min(i => i.StartTime), EndTime = g.Max(i => i.EndTime), Breaks = g.Max(i => i.EndTime) - g.Min(i => i.StartTime) - new TimeSpan(g.Sum(i => i.Duration().Ticks)) }).ToList();
        }

        public TimeSpan RemainingTime => TotalRequiredTime - TotalTime;

        public TimeSpan TotalTime
        {
            get
            {
                return (from i in ProjectTimes select i.Duration).Sum();
            }
        }

        public Dictionary<DayOfWeek, TimeSpan> DailyTime
        {
            get
            {
                // Gather all time by days.
                // Combine the list of dictionaries in ProjectTime.Time into one dictionary of DayOfWeek:Sum(TimeSpan) entries.
                var result = new Dictionary<DayOfWeek, TimeSpan>();
                foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
                {
                    result[d] = (from i in ProjectTimes select i.Duration).Sum();
                }
                return result;
            }
        }

        public Dictionary<DayOfWeek, TimeSpan> DailyRemainingTime
        {
            get
            {
                var result = new Dictionary<DayOfWeek, TimeSpan>();
                foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
                {
                    result[d] = RequiredTime[d] - (from i in ProjectTimes where i.Date.DayOfWeek == d select i.Duration).Sum();
                }
                return result;
            }
        }

        public DateTime? ExpectedFinishTime
        {
            get
            {
                // Last end time for today plus today's remaining hours.
                if (DayTimes == null) return null;
                DayTimes first = null;
                foreach (var i in DayTimes)
                {
                    if (i.Date == DateTime.Today)
                    {
                        first = i;
                        break;
                    }
                }

                if (first != null)
                    return first.EndTime +
                           DailyRemainingTime[DateTime.Today.DayOfWeek];

                return null;
            }
        }

        public TimeSpan TotalRequiredTime => RequiredTime.Select(i => i.Value).Sum();

        public void FlexTime(string project)
        {
            // For each day of the week, add an adjustment to match expected hours.
            var remainders = DailyRemainingTime;
            var adjustment = new TimeSpan(0, 0, 0);
            for (var d = FromDate; d <= ToDate; d = d.AddDays(1)) 
            {
                if (ProjectTimes.Where(i => i.Project == project && i.Date == d).Count() == 0)
                {
                    ProjectTimes.Add(new ProjectTime { Project = project, Date = d, Duration = new TimeSpan() });
                }
                var p = ProjectTimes.Where(i => i.Project == project && i.Date == d).First();
                if (remainders[d.DayOfWeek].Ticks < 0)
                {
                    adjustment = adjustment + remainders[d.DayOfWeek];
                    p.Duration = p.Duration + remainders[d.DayOfWeek];
                }
                else
                {
                    p.Duration = p.Duration - adjustment;
                    adjustment = new TimeSpan(0, 0, 0);
                }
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
