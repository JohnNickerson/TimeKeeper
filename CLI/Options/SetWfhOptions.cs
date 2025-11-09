using System;
using System.Net;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("set-wfh", HelpText = "Mark (or unmark) a day as Work From Home")]
    public class SetWfhOptions : GeneralOptions
    {
        [Option('s', "start", HelpText = "The first day of the WFH period.", Required = true)]
        public DateTime StartDay { get; set; }

        [Option('e', "end", HelpText = "The last day of the WFH period. Length is assumed 1 day if not provided.")]
        public DateTime? EndDay { get; set; }

        [Option("clear", HelpText = "Use this option to remove the 'worked from home' flag for the day(s).", Default = false)]
        public bool RemoveWfhFlag { get; set; }
    }
}
