using System;
using System.Net;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("add-wfh", HelpText = "Mark (or unmark) a day as Work From Home")]
    public class AddWfhOptions : GeneralOptions
    {
        [Option('s', "start", HelpText = "The first day of the holiday or leave period.", Required = true)]
        public DateTime StartDay { get; set; }

        [Option('e', "end", HelpText = "The last day of the holiday or leave period. Length is assumed 1 day if not provided.")]
        public DateTime? EndDay { get; set; }

        [Option("remove", HelpText = "Set to remove the 'worked from home' flag for the day. Omit to set.", Default = false)]
        public bool RemoveWfhFlag { get; set; }
    }
}
