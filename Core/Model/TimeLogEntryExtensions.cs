using System;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public static class TimeLogEntryExtensions
    {
        public static TimeSpan Duration(this TimeLogEntry item)
        {
            return item.EndTime - item.StartTime;
        }
    }
}
