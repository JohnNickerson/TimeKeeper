using System;
using System.Net;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("add-holiday", HelpText = "Adds a new holiday to the list")]
    public class AddHolidayOptions : GeneralOptions
    {
        [Option('s', "start", HelpText = "The first day of the holiday or leave period.", Required = true)]
        public DateTime StartDay { get; set; }

        [Option('e', "end", HelpText = "The last day of the holiday or leave period. Length is assumed 1 day if not provided.")]
        public DateTime? EndDay { get; set; }

        [Option("name", HelpText = "The name of the holiday, if appropriate.", Default = "Personal Leave")]
        public string Name { get; set; }

        [Option("hours", HelpText = "The number of work hours (0 = full day off)")]
        public decimal WorkHours { get; set; }

        [Option("wfh", HelpText = "Set to true to indicate that the day was worked from home.", Default = false)]
        public bool WorkedFromHome { get; set; }

        [Option("overwrite", HelpText = "Set to true to overwrite an existing holiday on the same date(s).", Default = false)]
        public bool OverwriteExisting { get; set; }
    }
}
