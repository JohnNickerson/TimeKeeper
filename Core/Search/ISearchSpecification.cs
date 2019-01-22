namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public interface ISearchSpecification<T>
    {
        bool IsSatisfiedBy(T b);
    }
}
