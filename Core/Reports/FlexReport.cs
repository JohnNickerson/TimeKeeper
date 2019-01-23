using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Reports
{
    public class FlexReport
    {
        public DateTime StartDate { get; set; }
        public List<FlexWeeklyTime> FlexTimes { get; set; }
        public TimeSpan TotalFlexTime { get; set; }
    }

    public class FlexWeeklyTime
    {
        public DateTime WeekEndDate { get; set; }
        public TimeSpan ExpectedHours { get; set; }
        public TimeSpan WorkedHours { get; set; }
        public TimeSpan FlexTime => WorkedHours - ExpectedHours;
    }
}
