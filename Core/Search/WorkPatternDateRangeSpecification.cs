using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class WorkPatternDateRangeSpecification : ISearchSpecification<DefaultWorkPattern>
    {
        public WorkPatternDateRangeSpecification(DateTime startDate, DateTime endDate)
        {
            StartDate = startDate;
            EndDate = endDate;
        }

        public DateTime StartDate { get; }
        public DateTime EndDate { get; }

        public bool IsSatisfiedBy(DefaultWorkPattern b)
        {
            return (b.EndDate ?? DateTime.MaxValue) >= StartDate && b.StartDate <= EndDate;
        }
    }
}
