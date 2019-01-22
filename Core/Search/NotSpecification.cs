using System.Collections.Generic;
using System.Linq;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class NotSpecification<T> : ISearchSpecification<T>
    {
        private List<ISearchSpecification<T>> _conditions;

        public NotSpecification(params ISearchSpecification<T>[] cond)
        {
            _conditions = new List<ISearchSpecification<T>>();
            _conditions.AddRange(cond);
        }

        public bool IsSatisfiedBy(T b)
        {
            return !_conditions.Any(c => c.IsSatisfiedBy(b));
        }
    }
}
