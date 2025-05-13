using System;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class PartialIdSpecification : ISearchSpecification<TimeLogEntry>
    {
        private string value;

        public PartialIdSpecification(string value)
        {
            this.value = value;
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return b.ID.ToString().StartsWith(value, StringComparison.OrdinalIgnoreCase);
        }
    }
}