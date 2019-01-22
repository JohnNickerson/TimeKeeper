using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class FlexOptions : GeneralOptions
    {
        [Option('w', "weeks", HelpText = "The number of weeks to look back.", DefaultValue = 8)]
        public int Weeks { get; set; }
    }
}
