using System;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("search-holidays", HelpText = "Search the list of holidays")]
    public class SearchHolidayOptions : GeneralOptions
    {
        [Option('n', "name", HelpText = "Partial holiday name to search for.")]
        public string Name { get; set; }

        [Option('s', "start", HelpText = "The start date to search from")]
        public DateTime? StartDate { get; set; }

        [Option('e', "end", HelpText = "The end date to search for")]
        public DateTime? EndDate { get; set; }

        public ISearchSpecification<Holiday> SearchSpecification
        {
            get
            {
                ISearchSpecification<Holiday> g = new HolidayDateRangeSpecification(StartDate ?? DateTime.Today, EndDate ?? DateTime.MaxValue);
                if (!string.IsNullOrEmpty(Name))
                {
                    g = new AndSpecification<Holiday>(g, new HolidayNameSpecification { Name = Name });
                }

                return g;
            }
        }
    }
}
