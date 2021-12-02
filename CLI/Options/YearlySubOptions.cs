using System;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("yearly", HelpText = "Generate a yearly report")]
    public class YearlySubOptions : GeneralOptions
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
    }
}
