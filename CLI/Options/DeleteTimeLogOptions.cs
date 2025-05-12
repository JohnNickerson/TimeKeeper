using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("delete", HelpText = "Removes a time log entry from the list")]
    public class DeleteTimeLogOptions : GeneralOptions
    {
        [Option('i', "id", HelpText = "The beginning of the ID of the time log entry to delete.", Required = true)]
        public string ID { get; set; }
    }
}