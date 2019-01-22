using System;
using AssimilationSoftware.PimData.Model;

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
