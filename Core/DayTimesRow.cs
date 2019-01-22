using System;

namespace AssimilationSoftware.TimeKeeper.Core
{
    public class DayTimes
    {

        public DateTime Date { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public TimeSpan Breaks { get; set; }
    }
}
