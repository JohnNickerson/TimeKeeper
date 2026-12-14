using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("del-work-pattern", HelpText = "Removes a work pattern from the list")]
    internal class DeleteWorkPatternOptions : GeneralOptions
    {
        [Option('i', "id", HelpText = "The beginning of the ID of the work pattern to delete.", Required = true)]
        public string ID { get; set; }
    }
}
