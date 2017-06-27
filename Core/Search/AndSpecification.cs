using AssimilationSoftware.PimData.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class AndSpecification : ISearchSpecification<TimeLogEntry>
    {
        private List<ISearchSpecification<TimeLogEntry>> _conditions;

        public AndSpecification(params ISearchSpecification<TimeLogEntry>[] conds)
        {
            _conditions = new List<ISearchSpecification<TimeLogEntry>>();
            _conditions.AddRange(conds);
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            bool sat = true;
            foreach (var cond in _conditions)
            {
                sat &= cond.IsSatisfiedBy(b);
                if (!sat) break;
            }
            return sat;
        }
    }
}
