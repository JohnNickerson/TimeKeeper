using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;
using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class SearchOptions : GeneralOptions
    {
        [Option('f', "from", HelpText ="The date of the earliest records to return.")]
        public DateTime? MinDate { get; set; }

        [Option('t', "to", HelpText = "The date of the latest records to return.")]
        public DateTime? MaxDate { get; set; }

        [Option("project", HelpText = "The project to search for.")]
        public string Project { get; set; }

        [Option('c', "client", HelpText = "The client to search for.")]
        public string Client { get; set; }

        [Option('d', "desc", HelpText = "A description to search for.")]
        public string Description { get; set; }


        public ISearchSpecification<TimeLogEntry> SearchSpecification { get {
                ISearchSpecification<TimeLogEntry> result = new TrueSpecification<TimeLogEntry>();
                if (MinDate.HasValue)
                {
                    result = result.And(new MinDateSpecification(MinDate.Value));
                }
                if (MaxDate.HasValue)
                {
                    result = result.And(new MaxDateSpecification(MaxDate.Value));
                }
                if (!string.IsNullOrEmpty(Project))
                {
                    result = result.And(new ProjectSpecification(Project));
                }
                if (!string.IsNullOrEmpty(Client))
                {
                    result = result.And(new ClientSpecification(Client));
                }
                if (!string.IsNullOrEmpty(Description))
                {
                    result = result.And(new DescriptionSpecification(Description));
                }
                return result;
            } }
    }
}
