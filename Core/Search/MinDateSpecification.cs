using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class MinDateSpecification : ISearchSpecification<TimeLogEntry>
    {
        private DateTime value;

        public MinDateSpecification(DateTime value)
        {
            this.value = value;
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return b.StartTime >= value;
        }
    }
}
