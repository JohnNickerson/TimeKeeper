using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core
{
    public class WeeklyTimesheet
    {
        public Dictionary<DayOfWeek, DateTime> StartTimes { get; set; }
        public Dictionary<DayOfWeek, DateTime> EndTimes { get; set; }
        public WeeklyRow Breaks { get; set; }

        public Dictionary<string, WeeklyRow> ProjectTime { get; set; }

        public WeeklyTimesheet()
        {
            StartTimes = new Dictionary<DayOfWeek, DateTime>();
            EndTimes = new Dictionary<DayOfWeek, DateTime>();
            Breaks = new WeeklyRow();
            ProjectTime = new Dictionary<string, WeeklyRow>();
            RequiredTime = new TimeSpan(40, 0, 0);
        }

        public WeeklyTimesheet(PimData.Model.TimeLogEntry[] WeekTime) : this()
        {
            foreach (var t in WeekTime)
            {
                if (!StartTimes.ContainsKey(t.StartTime.DayOfWeek) || StartTimes[t.StartTime.DayOfWeek] < t.StartTime)
                {
                    StartTimes[t.StartTime.DayOfWeek] = t.StartTime;
                }
                if (!EndTimes.ContainsKey(t.EndTime.DayOfWeek) || EndTimes[t.EndTime.DayOfWeek] > t.EndTime)
                {
                    EndTimes[t.EndTime.DayOfWeek] = t.EndTime;
                }
                if (!ProjectTime.ContainsKey(t.Ticket))
                {
                    ProjectTime[t.Ticket] = new WeeklyRow { Project = t.Ticket };
                }
                ProjectTime[t.Ticket].Time[t.StartTime.DayOfWeek] = ProjectTime[t.Ticket].Time[t.StartTime.DayOfWeek] + t.Duration;
            }
        }

        public TimeSpan RemainingTime
        {
            get
            {
                return RequiredTime - TotalTime;
            }
        }

        public TimeSpan RequiredTime { get; set; }

        public TimeSpan TotalTime
        {
            get
            {
                return (from i in ProjectTime select i.Value.Total).Sum();
            }
        }

        public Dictionary<DayOfWeek, TimeSpan> DailyTime
        {
            get
            {
                // Gather all time by days.
                // Combine the list of dictionaries in ProjectTime.Time into one dictionary of DayOfWeek:Sum(TimeSpan) entries.
                Dictionary<DayOfWeek, TimeSpan> result = new Dictionary<DayOfWeek, TimeSpan>();
                foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
                {
                    result[d] = (from i in ProjectTime select i.Value.Time[d]).Sum();
                }
                return result;
            }
        }

        public Dictionary<DayOfWeek, TimeSpan> DailyRemainingTime
        {
            get
            {
                Dictionary<DayOfWeek, TimeSpan> result = new Dictionary<DayOfWeek, TimeSpan>();
                foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
                {
                    result[d] = new TimeSpan(8, 0, 0) - (from i in ProjectTime select i.Value.Time[d]).Sum();
                }
                return result;
            }
        }

        public DateTime ExpectedFinishTime
        {
            get
            {
                // Last end time for today plus today's remaining hours.
                return EndTimes[DateTime.Today.DayOfWeek] + DailyRemainingTime[DateTime.Today.DayOfWeek];
            }
        }
    }
}
