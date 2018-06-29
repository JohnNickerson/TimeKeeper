using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class HolidayDateRangeSpecification : ISearchSpecification<Holiday>
    {
        public HolidayDateRangeSpecification(DateTime from, DateTime to)
        {
            this.Start = from;
            this.End = to;
        }

        public DateTime Start { get; set; }
        public DateTime End { get; set; }

        public bool IsSatisfiedBy(Holiday b)
        {
            return Start <= b.Date.Date && b.Date.Date <= End;
        }
    }
}
