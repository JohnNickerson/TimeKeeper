using CommandLine;
using CommandLine.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    class Options
    {
        [Option('w', "weeksago", Required = false, HelpText = "The number of weeks to look back in time", DefaultValue = 0)]
        public int WeeksAgo { get; set; }
        
        [Option("configure", Required = false, HelpText = "Reconfigure the input file location")]
        public bool Configure { get; set; }

        [Option('d', "decimal", Required = false, DefaultValue = false, HelpText = "Display decimal hours instead of hours and minutes")]
        public bool Decimal { get; set; }

        [Option('s', "startend", Required = false, DefaultValue = false, HelpText = "Show start, end and breaks.")]
        public bool ShowStartAndEnd { get; set; }

        [Option('e', "endat", Required = false, HelpText = "Desired end time.")]
        public int EndAt { get; set; }

        [Option('o', "overtime", Required = false, DefaultValue = "???", HelpText = "The project to use for carrying overtime to the next day.")]
        public string FlexOvertime { get; set; }

        [Option("lunch", Required = false, DefaultValue = 0, HelpText = "Number of minutes to assume for lunch.")]
        public int LunchMinutes { get; set; }



        [HelpOption('?',"help")]
        public string GetUsage()
        {
            return HelpText.AutoBuild(this,
              (HelpText current) => HelpText.DefaultParsingErrorsHandler(this, current));
        }
    }
}
