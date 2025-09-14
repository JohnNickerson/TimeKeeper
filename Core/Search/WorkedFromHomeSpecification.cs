using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class WorkedFromHomeSpecification : ISearchSpecification<TimeLogEntry>
    {
        private readonly bool _workedFromHome;
        private readonly IExpectedHoursService _expectedHoursService;

        public WorkedFromHomeSpecification(bool workedFromHome, IExpectedHoursService expectedHoursService)
        {
            _workedFromHome = workedFromHome;
            _expectedHoursService = expectedHoursService;
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return !_workedFromHome || _expectedHoursService.GetExpectedWfh(b.StartTime.Date);
        }
    }
}
