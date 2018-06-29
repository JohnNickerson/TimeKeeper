using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
