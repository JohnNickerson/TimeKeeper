using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("del-holiday", HelpText = "Removes a holiday from the list")]
    public class DeleteHolidayOptions : GeneralOptions
    {
        [Option('i', "id", HelpText = "The beginning of the ID of the holiday to delete.", Required = true)]
        public string ID { get; set; }
    }
}
