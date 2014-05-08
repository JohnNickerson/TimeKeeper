using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    public class WeeklyRow
    {
        public string Project { get; set; }
        public Dictionary<DayOfWeek, TimeSpan> Time { get; set; }
        public TimeSpan Total
        {
            get
            {
                return (from t in Time select t.Value).Sum();
            }
        }

        public WeeklyRow()
        {
            Time = new Dictionary<DayOfWeek, TimeSpan>();
            foreach (DayOfWeek d in Enum.GetValues(typeof(DayOfWeek)))
            {
                Time[d] = new TimeSpan();
            }
        }
    }
}
