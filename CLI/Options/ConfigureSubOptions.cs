using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options;

[Verb("init", HelpText = "Reconfigure the file storage location")]
public class ConfigureSubOptions : GeneralOptions
{
    [Option('f', "folder", HelpText = "The location of the data folder.")]
    public string DataFilePath { get; set; }

    [Option('i', "default-import", Required = false, HelpText = "The default import type to use when importing data.")]
    public ImportFormat DefaultImportType { get; set; }

    [Option('v', "verbose", Default = false, HelpText = "Enable verbose output.")]
    public bool Verbose { get; set; } = false;

    public bool IsConfigSupplied => !string.IsNullOrWhiteSpace(DataFilePath) || !DefaultImportType.Equals(ImportFormat.None);
}
