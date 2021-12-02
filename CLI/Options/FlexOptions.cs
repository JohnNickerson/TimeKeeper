using System;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("flex", HelpText = "Summarises a number of previous weeks' over and undertime, with total.")]
    public class FlexOptions : GeneralOptions
    {
        [Option('w', "weeks", HelpText = "The number of weeks to look back.", Default = 8)]
        public int Weeks { get; set; }

        [Option('s', "start", HelpText = "The start date of the report.")]
        public DateTime? StartDate { get; set; }
    }
}
