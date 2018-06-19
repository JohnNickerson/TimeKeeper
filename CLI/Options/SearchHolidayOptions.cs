using CommandLine;
using CommandLine.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class SearchHolidayOptions : GeneralOptions
    {
        [Option('n', "name", HelpText = "Partial holiday name to search for.", Required = true)]
        public string Name { get; set; }
    }
}
