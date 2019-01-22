using AssimilationSoftware.PimData.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public static class SpecificationExtensionMethods
    {
        public static ISearchSpecification<TimeLogEntry> And(this ISearchSpecification<TimeLogEntry> specOne, ISearchSpecification<TimeLogEntry> specTwo)
        {
            return new AndSpecification<TimeLogEntry>(specOne, specTwo);
        }

        public static ISearchSpecification<TimeLogEntry> Or(this ISearchSpecification<TimeLogEntry> specOne, ISearchSpecification<TimeLogEntry> specTwo)
        {
            return new OrSpecification<TimeLogEntry>(specOne, specTwo);
        }

        public static ISearchSpecification<TimeLogEntry> Not(this ISearchSpecification<TimeLogEntry> negateMe)
        {
            return new NotSpecification<TimeLogEntry>(negateMe);
        }
    }
}
