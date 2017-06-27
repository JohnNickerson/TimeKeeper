using AssimilationSoftware.PimData.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class MaxDateSpecification : ISearchSpecification<TimeLogEntry>
    {
        private DateTime value;

        public MaxDateSpecification(DateTime value)
        {
            this.value = value;
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return b.EndTime <= value;
        }
    }
}
