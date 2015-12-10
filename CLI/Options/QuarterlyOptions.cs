using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class QuarterlyOptions : GeneralOptions
    {
        [Option('y', "year", HelpText = "The year to report on.")]
        public int Year { get; set; }

        [Option('q', "quarter", HelpText = "The quarter (1-4) to report on.")]
        public int Quarter { get; set; }

        public int YearsAgo { get; set; }
        public int QuartersAgo { get; set; }
    }
}
