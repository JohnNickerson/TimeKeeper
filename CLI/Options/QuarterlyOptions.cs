using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("quarterly", HelpText = "Generate a quarterly report")]
    public class QuarterlyOptions : GeneralOptions
    {
        [Option('y', "year", HelpText = "The year to report on.")]
        public int Year { get; set; }

        [Option('q', "quarter", HelpText = "The quarter (1-4) to report on.")]
        public int Quarter { get; set; }

        public int YearsAgo { get; set; }
        public int QuartersAgo { get; set; }
    }
}
