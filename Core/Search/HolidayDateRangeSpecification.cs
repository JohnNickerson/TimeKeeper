using System;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class HolidayDateRangeSpecification : ISearchSpecification<Holiday>
    {
        public HolidayDateRangeSpecification(DateTime from, DateTime to)
        {
            Start = from;
            End = to;
        }

        public DateTime Start { get; set; }
        public DateTime End { get; set; }

        public bool IsSatisfiedBy(Holiday b)
        {
            return Start <= b.Date.Date && b.Date.Date <= End;
        }
    }
}
