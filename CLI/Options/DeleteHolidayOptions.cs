using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class DeleteHolidayOptions : GeneralOptions
    {
        [Option('i', "id", HelpText = "The beginning of the ID of the holiday to delete.", Required = true)]
        public string ID { get; set; }
    }
}
