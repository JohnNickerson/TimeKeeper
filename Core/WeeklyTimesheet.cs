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

        public List<WeeklyRow> ProjectTime { get; set; }

        public WeeklyTimesheet()
        {
            StartTimes = new Dictionary<DayOfWeek, DateTime>();
            EndTimes = new Dictionary<DayOfWeek, DateTime>();
            Breaks = new WeeklyRow();
            ProjectTime = new List<WeeklyRow>();
            RequiredTime = new TimeSpan(40, 0, 0);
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
                return (from i in ProjectTime select i.Total).Sum();
            }
        }
    }
}
