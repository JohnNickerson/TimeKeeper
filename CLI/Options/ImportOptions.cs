using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class ImportOptions : GeneralOptions
    {
        [Option('f', "file", HelpText = "The name of the file to import (CSV format).", Required = true)]
        public string FileName { get; set; }
    }
}
