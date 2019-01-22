using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class DeleteHolidayOptions : GeneralOptions
    {
        [Option('i', "id", HelpText = "The beginning of the ID of the holiday to delete.", Required = true)]
        public string ID { get; set; }
    }
}
