using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public class WeeklyQuery
    {
        #region Fields

        private DateTime _startDate;
        private DateTime _endDate;
        private Dictionary<string, WeeklyQueryRow> _projectRows;
        private WeeklyQueryRow _totalRow;
        private DateTime _lastStartTime;
        private string _currentProjectName;
        private IExpectedHoursService _expectedHours;
        private bool _distributeOvertime;

        #endregion
    }
}
