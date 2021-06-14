using CommandLine;
using CommandLine.Text;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    public class Verbs
    {
        #region Commands
        [VerbOption("init", HelpText = "Reconfigure the input file location")]
        public ConfigureSubOptions ConfigureVerb { get; set; }

        [VerbOption("add-holiday", HelpText = "Adds a new holiday to the list")]
        public AddHolidayOptions AddHolidayVerb { get; set; }

        [VerbOption("add-wfh", HelpText = "Mark (or unmark) a day as Work From Home")]
        public AddWfhOptions AddWfhVerb { get; set; }

        [VerbOption("del-holiday", HelpText = "Removes a holiday from the list")]
        public DeleteHolidayOptions DeleteHolidayVerb { get; set; }

        [VerbOption("search-holidays", HelpText = "Search the list of holidays")]
        public SearchHolidayOptions SearchHolidayVerb { get; set; }

        [VerbOption("weekly", HelpText = "Generate a weekly report")]
        public WeeklySubOptions WeeklyVerb { get; set; }

        [VerbOption("monthly", HelpText = "Generate a monthly report")]
        public MonthlySubOptions MonthlyVerb { get; set; }

        [VerbOption("quarterly", HelpText = "Generate a quarterly report")]
        public QuarterlyOptions QuarterlyVerb { get; set; }

        [VerbOption("yearly", HelpText = "Generate a yearly report")]
        public YearlySubOptions YearlyVerb { get; set; }

        [VerbOption("search", HelpText = "Searches the time log.")]
        public SearchOptions SearchVerb { get; set; }

        [VerbOption("flex", HelpText = "Summarises a number of previous weeks' over and undertime, with total.")]
        public FlexOptions FlexVerb { get; set; }

        [VerbOption("commit", HelpText = "Commits in-progress changes and updates the primary data file.")]
        public CommitOptions CommitVerb { get; set; }

        [VerbOption("import", HelpText = "Imports data from TimeKeeper v0.7 files.")]
        public ImportOptions ImportVerb { get; set; }
        #endregion



        [HelpVerbOption]
        public string GetUsage(string verb)
        {
            return HelpText.AutoBuild(this, verb);
        }
    }

    public class GeneralOptions
    {
        [Option('p', "pause", Required = false, DefaultValue = false, HelpText = "Pause when finished.")]
        public bool PauseAtEnd { get; set; }
    }

    public class ConfigureSubOptions : GeneralOptions
    {
        [Option('f', "file", Required = true, HelpText = "The location of the data file.")]
        public string FileName { get; set; }

        [Option('h', "holidays", Required = true, HelpText = "The location of the holiday data file.")]
        public string HolidaysFileName { get; set; }

        public bool IsValid => !string.IsNullOrEmpty(FileName) && !string.IsNullOrEmpty(HolidaysFileName);
    }

    public class WeeklySubOptions : GeneralOptions
    {
        [Option('d', "decimal", Required = false, DefaultValue = false, HelpText = "Display decimal hours instead of hours and minutes")]
        public bool Decimal { get; set; }

        [Option('w', "weeksago", Required = false, HelpText = "The number of weeks to look back in time", DefaultValue = 0)]
        public int WeeksAgo { get; set; }

        private bool _startend;
        [Option('s', "startend", Required = false, DefaultValue = false, HelpText = "Show start, end and breaks.")]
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

        [Option('o', "overtime", Required = false, HelpText = "The project to use for carrying overtime to the next day.")]
        public string FlexOvertime { get; set; }

        [Option('l', "lunch", Required = false, DefaultValue = 0, HelpText = "Number of minutes to assume for lunch.")]
        public int LunchMinutes { get; set; }
		
		[Option('f', "finished", Required = false, DefaultValue = false, HelpText = "Finished for the day? Exclude time from last finished interval to now.")]
		public bool Finished{get;set;}
    }
}
