using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class HolidayNameSpecification : ISearchSpecification<Holiday>
    {
        public string Name{ get; set; }

        public bool IsSatisfiedBy(Holiday b)
        {
            return b.Title.ToLower().Contains(Name.ToLower());
        }
    }
}
