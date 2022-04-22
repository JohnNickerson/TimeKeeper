using CommandLine;
using CommandLine.Text;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class GeneralOptions
    {
        [Option('p', "pause", Required = false, Default = false, HelpText = "Pause when finished.")]
        public bool PauseAtEnd { get; set; }
    }

    [Verb("init", HelpText = "Reconfigure the input file location")]
    public class ConfigureSubOptions : GeneralOptions
    {
        [Option('f', "file", Required = true, HelpText = "The location of the data file.")]
        public string FileName { get; set; }

        [Option('h', "holidays", Required = true, HelpText = "The location of the holiday data file.")]
        public string HolidaysFileName { get; set; }

        public bool IsValid => !string.IsNullOrEmpty(FileName) && !string.IsNullOrEmpty(HolidaysFileName);
    }

    [Verb("weekly", HelpText = "Generate a weekly report")]
    public class WeeklySubOptions : GeneralOptions
    {
        [Option('d', "decimal", Required = false, Default = false, HelpText = "Display decimal hours instead of hours and minutes")]
        public bool Decimal { get; set; }

        [Option('w', "weeksago", Required = false, HelpText = "The number of weeks to look back in time", Default = 0)]
        public int WeeksAgo { get; set; }

        private bool _startend;
        [Option('s', "startend", Required = false, Default = false, HelpText = "Show start, end and breaks.")]
        public bool ShowStartAndEnd
        {
            get
            {
                return _startend || EndAt > 0 || LunchMinutes > 0;
            }
            set
            {
                _startend = value;
            }
        }

        [Option('e', "endat", Required = false, HelpText = "Desired end time.")]
        public int EndAt { get; set; }

        [Option('o', "overtime", Required = false, Default = false, HelpText = "Carry overtime to the next day.")]
        public bool FlexOvertime { get; set; }

        [Option('l', "lunch", Required = false, Default = 0, HelpText = "Number of minutes to assume for lunch.")]
        public int LunchMinutes { get; set; }

        [Option('f', "finished", Required = false, Default = false, HelpText = "Finished for the day? Exclude time from last finished interval to now.")]
        public bool Finished { get; set; }
    }
}
