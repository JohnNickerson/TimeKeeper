using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class FlexOptions : GeneralOptions
    {
        [Option('w', "weeks", HelpText = "The number of weeks to look back.", DefaultValue = 8)]
        public int Weeks { get; set; }

        [Option('h', "hours", HelpText = "The total number of expected hours per week.", DefaultValue = 40)]
        public double WeeklyHours { get; set; }

        [Option("leave", HelpText = "The number of leave hours taken over the given time.", DefaultValue = 0)]
        public double AdjustmentHours { get; set; }
    }
}
