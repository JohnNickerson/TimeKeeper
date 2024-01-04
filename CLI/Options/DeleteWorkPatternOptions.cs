using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("del-work-pattern", HelpText = "Removes a work pattern from the list")]
    internal class DeleteWorkPatternOptions : GeneralOptions
    {
        [Option('i', "id", HelpText = "The beginning of the ID of the work pattern to delete.", Required = true)]
        public string ID { get; set; }
    }
}
