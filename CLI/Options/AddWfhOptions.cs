using System;
using System.Net;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class AddWfhOptions : GeneralOptions
    {
        [Option('s', "start", HelpText = "The first day of the holiday or leave period.", Required = true)]
        public DateTime StartDay { get; set; }

        [Option('e', "end", HelpText = "The last day of the holiday or leave period. Length is assumed 1 day if not provided.")]
        public DateTime? EndDay { get; set; }

        [Option("wfh", HelpText = "Set to true to indicate that the day was worked from home.", DefaultValue = true)]
        public bool WorkedFromHome { get; set; }
    }
}
