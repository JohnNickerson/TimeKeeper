using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    public class WeeklyTimesheet
    {
        public Dictionary<DayOfWeek, DateTime> StartTimes { get; set; }
        public Dictionary<DayOfWeek, DateTime> EndTimes { get; set; }
        public WeeklyRow Breaks { get; set; }

        public List<WeeklyRow> ProjectTime { get; set; }

    }
}
