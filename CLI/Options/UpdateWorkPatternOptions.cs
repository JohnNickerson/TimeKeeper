using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("update-work-pattern", HelpText = "Modify a work pattern record - eg set new end date.")]
    internal class UpdateWorkPatternOptions : GeneralOptions
    {
        [Option('i', "id", HelpText = "The beginning of the ID of the work pattern to update.", Required = true)]
        public string ID { get; set; }

        [Option('s', "start", HelpText = "The first day when the work pattern applies.")]
        public DateTime? StartDay { get; set; }

        [Option('e', "end", HelpText = "The last day when the work pattern applies. Assumed to be open-ended if not provided.")]
        public DateTime? EndDay { get; set; }

        [Option("clear-end", HelpText = "True to remove the end date.", Default = false)]
        public bool ClearEndDate { get; set; }

        [Option("name", HelpText = "A new name for the pattern, if appropriate.", Default = "")]
        public string Name { get; set; }

        [Option("hours", HelpText = "The expected number of work hours over the week, Sunday to Saturday, comma-separated (0 = full day off)")]
        public string WorkHours { get; set; }

        [Option("wfh", HelpText = "The default work-from-home status over the week, Sunday to Saturday, comma-separated (True = work from home)")]
        public string WorkFromHome { get; set; }
    }
}
