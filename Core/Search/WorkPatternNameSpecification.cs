using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class WorkPatternNameSpecification : ISearchSpecification<DefaultWorkPattern>
    {
        public string Name { get; set; }

        public bool IsSatisfiedBy(DefaultWorkPattern b)
        {
            return b.Name.ToLower().Contains(Name.ToLower());
        }
    }
}
