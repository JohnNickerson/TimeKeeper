using System;
using System.Collections.Generic;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Search;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("search", HelpText = "Searches the time log.")]
    public class SearchOptions : GeneralOptions
    {
        [Option('f', "from", HelpText = "The date of the earliest records to return.")]
        public DateTime? MinDate { get; set; }

        [Option('t', "to", HelpText = "The date of the latest records to return.")]
        public DateTime? MaxDate { get; set; }

        [Option("project", HelpText = "The project to search for.")]
        public string Project { get; set; }

        [Option('c', "client", HelpText = "The client to search for.")]
        public string Client { get; set; }

        [Option('d', "desc", HelpText = "A description to search for.")]
        public string Description { get; set; }

        [Option('v', "verbose", HelpText = "True to display verbose output (with IDs). Omit to display only the summary.", Default = false)]
        public bool Verbose { get; set; }

        [Option("wfh", HelpText = "True to include only hours flagged as worked from home. Omit to include all hours.", Default = false)]
        public bool WorkedFromHome { get; set; }


        public ISearchSpecification<TimeLogEntry> GetSearchSpecification(IExpectedHoursService expectedHoursService)
        {
            var result = new List<ISearchSpecification<TimeLogEntry>>();
            if (MinDate.HasValue)
            {
                result.Add(new MinDateSpecification(MinDate.Value));
            }

            if (MaxDate.HasValue)
            {
                result.Add(new MaxDateSpecification(MaxDate.Value));
            }

            if (!string.IsNullOrEmpty(Project))
            {
                result.Add(new ProjectSpecification(Project));
            }

            if (!string.IsNullOrEmpty(Client))
            {
                result.Add(new ClientSpecification(Client));
            }

            if (!string.IsNullOrEmpty(Description))
            {
                result.Add(new DescriptionSpecification(Description));
            }

            if (WorkedFromHome)
            {
                result.Add(new WorkedFromHomeSpecification(WorkedFromHome, expectedHoursService));
            }

            return new AndSpecification<TimeLogEntry>(result.ToArray());
        }
    }
}
