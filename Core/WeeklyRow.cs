using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core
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

        public TimeSpan Sunday
        {
            get
            {
                return Time[DayOfWeek.Sunday];
            }
            set
            {
                Time[DayOfWeek.Sunday] = value;
            }
        }

        public TimeSpan Monday
        {
            get
            {
                return Time[DayOfWeek.Monday];
            }
            set
            {
                Time[DayOfWeek.Monday] = value;
            }
        }

        public TimeSpan Tuesday
        {
            get
            {
                return Time[DayOfWeek.Tuesday];
            }
            set
            {
                Time[DayOfWeek.Tuesday] = value;
            }
        }

        public TimeSpan Wednesday
        {
            get
            {
                return Time[DayOfWeek.Wednesday];
            }
            set
            {
                Time[DayOfWeek.Wednesday] = value;
            }
        }

        public TimeSpan Thursday
        {
            get
            {
                return Time[DayOfWeek.Thursday];
            }
            set
            {
                Time[DayOfWeek.Thursday] = value;
            }
        }

        public TimeSpan Friday
        {
            get
            {
                return Time[DayOfWeek.Friday];
            }
            set
            {
                Time[DayOfWeek.Friday] = value;
            }
        }

        public TimeSpan Saturday
        {
            get
            {
                return Time[DayOfWeek.Saturday];
            }
            set
            {
                Time[DayOfWeek.Saturday] = value;
            }
        }
    }
}
