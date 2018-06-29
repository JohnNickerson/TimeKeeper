using AssimilationSoftware.PimData.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
