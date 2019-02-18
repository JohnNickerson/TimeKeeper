using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
