using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("add-work-pattern", HelpText = "Add a new work pattern record for default daily hours and work-from-home status.")]
    internal class AddWorkPatternOptions : GeneralOptions
    {
        [Option('s', "start", HelpText = "The first day when the work pattern applies.", Required = true)]
        public DateTime StartDay { get; set; }

        [Option('e', "end", HelpText = "The last day when the work pattern applies. Assumed to be open-ended if not provided.")]
        public DateTime? EndDay { get; set; }

        [Option("name", HelpText = "A name for the pattern, if appropriate.", Default = "")]
        public string Name { get; set; }

        [Option("hours", HelpText = "The expected number of work hours over the week, Sunday to Saturday, comma-separated (0 = full day off)", Default = "0,8,8,8,8,8,0")]
        public string WorkHours { get; set; }

        [Option("wfh", HelpText = "The default work-from-home status over the week, Sunday to Saturday, comma-separated (True = work from home)", Default = "False,True,True,True,True,True,False")]
        public string WorkFromHome { get; set; }
    }
}
