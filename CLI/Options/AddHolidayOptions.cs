using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class AddHolidayOptions : GeneralOptions
    {
        [Option('s', "start", HelpText = "The first day of the holiday or leave period.", Required = true)]
        public DateTime StartDay { get; set; }

        [Option('e', "end", HelpText = "The last day of the holiday or leave period. Length is assumed 1 day if not provided.")]
        public DateTime? EndDay { get; set; }

        [Option("name", HelpText = "The name of the holiday, if appropriate.", DefaultValue = "Personal Leave")]
        public string Name { get; set; }
    }
}
