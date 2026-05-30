using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("import", HelpText = "Imports data from external files.")]
    public class ImportOptions : GeneralOptions
    {
        [Option('f', "file", HelpText = "The name of the file to import (CSV format).", Required = true)]
        public string FileName { get; set; }

        [Option('t', "type", HelpText = "The format of the source file. Supported formats: 'clockify', 'tk07', 'clockify-txt']", Default = "clockify")]
        public string SourceType { get; set; } 
    }
}
