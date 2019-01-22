using System;
using AssimilationSoftware.PimData.Model;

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
