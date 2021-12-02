using System;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("monthly", HelpText = "Generate a monthly report")]
    public class MonthlySubOptions : GeneralOptions
    {
        private int _year;
        [Option('y', "year", HelpText = "Sets the year to report on.")]
        public int Year
        {
            get
            {
                if (_year == 0)
                {
                    return DateTime.Now.Year;
                }

                return _year;
            }
            set
            {
                _year = value;
            }
        }

        private int _month;
        [Option('m', "month", HelpText = "Sets the month to report on.")]
        public int Month
        {
            get
            {
                if (_month == 0)
                {
                    return DateTime.Today.Month;
                }

                return _month;
            }
            set
            {
                _month = value;
            }
        }
    }
}
