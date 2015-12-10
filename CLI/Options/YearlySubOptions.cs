using CommandLine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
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
                else
                {
                    return _year;
                }
            }
            set
            {
                _year = value;
            }
        }
    }
}
