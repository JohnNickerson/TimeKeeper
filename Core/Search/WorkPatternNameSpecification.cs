using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
