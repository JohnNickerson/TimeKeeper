using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public class WeeklyQueryRow
    {
        #region Fields

        private string _projectName;
        private TimeSpan[] _time;

        #endregion

        #region Constructors

        public WeeklyQueryRow(string project = "???")
        {
            _projectName = project;
            _time = new TimeSpan[7];
            for (var i = 0; i < 7; i++)
            {
                _time[i] = new TimeSpan(0);
            }
        }
        #endregion
    }

    public class DayTimes
    {

        public DateTime Date { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public TimeSpan Breaks { get; set; }
    }
}
