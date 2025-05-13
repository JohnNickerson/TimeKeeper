using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public interface ISearchSpecificationFactory<T>
    {
        ISearchSpecification<TimeLogEntry> GetSearchSpecification();
    }
}