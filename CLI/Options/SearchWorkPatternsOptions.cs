using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;
using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("search-work-patterns", HelpText = "Search the work pattern data")]
    internal class SearchWorkPatternsOptions : GeneralOptions
    {
        [Option('n', "name", HelpText = "Partial work pattern name to search for.")]
        public string Name { get; set; }

        [Option('s', "start", HelpText = "The start date to search from")]
        public DateTime? StartDate { get; set; }

        [Option('e', "end", HelpText = "The end date to search for")]
        public DateTime? EndDate { get; set; }

        public ISearchSpecification<DefaultWorkPattern> Specification { get
            {
                ISearchSpecification<DefaultWorkPattern> g = new WorkPatternDateRangeSpecification(StartDate ?? DateTime.Today, EndDate ?? DateTime.MaxValue);
                if (!string.IsNullOrEmpty(Name))
                {
                    g = new AndSpecification<DefaultWorkPattern>(g, new WorkPatternNameSpecification { Name = Name });
                }

                return g;
            }
        }
    }
}
