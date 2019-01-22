using AssimilationSoftware.PimData.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class DescriptionSpecification : ISearchSpecification<TimeLogEntry>
    {
        private string description;

        public DescriptionSpecification(string description)
        {
            this.description = description.ToLower();
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return b.Note.ToLower().Contains(description);
        }
    }
}
