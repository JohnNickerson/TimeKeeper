using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using AssimilationSoftware.PimData;
using AssimilationSoftware.TimeKeeper.CLI.Properties;
using AssimilationSoftware.PimData.Model;
using System.Reflection;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    class Program
    {
        static bool fraction = false;

        static void Main(string[] args)
        {
            var options = new Options();
            if (CommandLine.Parser.Default.ParseArguments(args, options))
            {
            }
            else
            {
                return;
            }

            DateTime targetday = DateTime.Today;
            // Read an argument from the command line and go back that number of weeks.
            try
            {
                targetday = targetday.AddDays(-7 * options.WeeksAgo);
            }
            catch (Exception)
            {
                Console.WriteLine("Parse error: can't go back {0} weeks.", options.WeeksAgo);
            }
            fraction = options.Decimal;

            Dictionary<String, TimeSpan> weektotals = new Dictionary<string, TimeSpan>();
            string[] hourstrings = System.Configuration.ConfigurationManager.AppSettings["hours"].Split(';', ',');
            List<float> dayhours = new List<float>();
            foreach (string hour in hourstrings)
            {
                dayhours.Add(float.Parse(hour));
            }
            Timesheet alltimes = new Timesheet(targetday, dayhours.ToArray());

            // Add (optional) lunch duration.
            // Not marked with ignore stars ("Lunch**") because that would have no effect.
            // Number is negated or else it counts as productive time.
            alltimes.AddTime(targetday, "Lunch", new TimeSpan(0, -options.LunchMinutes, 0));

            if (!Settings.Default.Configured || options.Configure)
            {
                Settings.Default.LocalFile = ConfigurePath(Settings.Default.LocalFile, "Configure path to time log file", false);

                Console.WriteLine();
                Settings.Default.Configured = true;
                Settings.Default.Save();
            }

            string filename = Settings.Default.LocalFile;
            var mapper = new AssimilationSoftware.PimData.Mappers.TimeLogEntryDiskMapper(filename);
            List<TimeLogEntry> timelog = mapper.LoadAll();

            DateTime last_time = DateTime.MinValue;

            foreach (TimeLogEntry tag in timelog)
            //while (!parser.EOF)
            {
                //TimeTag tag = parser.GetNext();
                if (tag != null)
                {
                    //Console.WriteLine(line);
                    DateTime time = tag.EndTime;
                    last_time = time;
                    // Project name. Add to weekly totals.
                    if (!weektotals.ContainsKey(tag.Ticket))
                    {
                        weektotals[tag.Ticket] = new TimeSpan(0);
                    }
                    weektotals[tag.Ticket] += tag.Duration;
                    alltimes.AddTime(tag, tag.Duration);
                }
            }

            DateTime endat = DateTime.Now;
            if (options.EndAt != 0)
            {
                int changetime = options.EndAt;
                int minutes;
                int hours = Math.DivRem(changetime, 100, out minutes);
                endat = endat.AddHours(hours - endat.Hour);
                endat = endat.AddMinutes(minutes - endat.Minute);
                Console.WriteLine("Calculating end of day at {0}", endat);
            }
            if (options.LunchMinutes != 0)
            {
                Console.WriteLine("Including {0} minute lunch break.", options.LunchMinutes);
            }
            if (last_time.Date.Equals(DateTime.Today) && last_time.AddMinutes(5) < endat)
            {
                // Add an "unknown" project for the remaining time.
                string surplus_proj = (options.FlexOvertime == null ? "???" : options.FlexOvertime);
                alltimes.AddTime(last_time, surplus_proj, endat.Subtract(last_time));
            }
            if (options.FlexOvertime != null)
            {
                alltimes.DistributeOvertime(options.FlexOvertime);
            }

            // Print the results.
            if (targetday != DateTime.Today)
            {
                DateTime sunday = targetday;
                DateTime saturday = targetday;
                while (sunday.DayOfWeek != DayOfWeek.Sunday) sunday = sunday.AddDays(-1);
                while (saturday.DayOfWeek != DayOfWeek.Saturday) saturday = saturday.AddDays(1);
                Console.WriteLine("Summary for week from {0:dd/MM/yyyy} to {1:dd/MM/yyyy}:", sunday, saturday);
                Console.WriteLine();
            }


            // TODO: Encapsulate into the Timesheet file?
            // Better to encapsulate the LINQ from the Windows version.
            TimeSpan overall = new TimeSpan(0);
            // Use two tabs to start the line.
            Console.Write("\t");
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                Console.Write("\t{0}", day.ToString().Substring(0, 3));
            }
            Console.WriteLine("\tTotal");
            // Start times.
            if (options.ShowStartAndEnd)
            {
                Console.Write("Start:\t");
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    Console.Write("\t{0:HH:mm}", alltimes.GetStartTime(day));
                }
                Console.WriteLine();
                Console.Write("End:\t");
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    Console.Write("\t{0:HH:mm}", alltimes.GetEndTime(day));
                }
                Console.WriteLine();
                Console.Write("Breaks:\t");
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    Console.Write("\t{0}", FormatLongTime(alltimes.GetBreakTotal(day), true));
                }
                Console.WriteLine();
                Console.WriteLine();
            }
            foreach (string project in alltimes.Projects)
            {
                if (alltimes.GetTotal(project).Ticks > 0 && !project.EndsWith("**") || project.Equals(options.FlexOvertime))
                {
                    if (project.Length >= 8)
                    {
                        Console.WriteLine("{0}", project);
                        Console.Write("\t\t");
                    }
                    else
                    {
                        Console.Write("{0}\t\t", project);
                    }
                    foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                    {
                        TimeSpan entry = alltimes.GetTime(day, project);
                        if (entry.Ticks == 0)
                        {
                            Console.Write("-\t");
                        }
                        else
                        {
                            Console.Write("{0}\t", FormatLongTime(entry, false));
                        }
                    }
                    TimeSpan projtotal = alltimes.GetTotal(project);
                    Console.WriteLine(FormatLongTime(projtotal, true));
                }
            }
            Console.WriteLine();
            Console.Write("Total\t\t");
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                TimeSpan total = alltimes.GetTotal(day);
                if (total.Ticks == 0)
                {
                    Console.Write("-\t");
                }
                else
                {
                    Console.Write("{0}\t", FormatLongTime(total, false));
                }
            }
            TimeSpan weektotal = alltimes.GetTotal();
            Console.WriteLine(FormatLongTime(weektotal, true));
            TimeSpan remain = alltimes.GetOvertime();
            Console.Write("Remaining\t");
            DateTime friday = DateTime.Today;
            while (friday.DayOfWeek != DayOfWeek.Friday) friday = friday.AddDays(1);
            int daysremaining = (friday - DateTime.Today).Days + 1;
            TimeSpan lefttoday = new TimeSpan(0);
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                DayOfWeek today = DateTime.Today.DayOfWeek;
                if (IsWeekend(day))
                {
                    Console.Write("-\t");
                }
                else
                {
                    Console.Write("{0}\t", FormatLongTime(alltimes.GetOvertime(day), false));
                }
            }
            Console.WriteLine("{0}", FormatLongTime(remain, true));

            if (options.EndAt == 0 && options.WeeksAgo == 0)
            {
                // Calculate end of day - final time plus remaining for the day.
                if (alltimes.GetOvertime(DateTime.Today.DayOfWeek).Ticks > 0)
                {
                    Console.WriteLine("\nToday can finish at: {0}", DateTime.Now.Add(alltimes.GetOvertime(DateTime.Today.DayOfWeek)));
                }
            }

#if DEBUG
            Console.WriteLine("Press a key to exit.");
            Console.ReadKey();
#endif
        }

        private static void PrintHelp()
        {
            Console.WriteLine("TimeKeeper (CLI) v{0}", Assembly.GetExecutingAssembly().GetName().Version);
            Console.WriteLine(@"
usage: TimeKeeper [options]

options:
    help    ?   Display this help text.

");
        }
        /// <summary>
        /// Determines whether a day of the week is considered a weekend.
        /// </summary>
        /// <param name="day">The day of the week to test.</param>
        /// <returns>True if the day of the week is on the weekend, false otherwise.</returns>
        private static bool IsWeekend(DayOfWeek day)
        {
            return day == DayOfWeek.Saturday || day == DayOfWeek.Sunday;
        }
        /// <summary>
        /// Formats a timespan value for printing, with an option to pad it out with spaces as required.
        /// </summary>
        /// <param name="time">The timespan value to format.</param>
        /// <param name="pad">True to pad out the hours value to two spaces if required, false to use just one character when hours are less than 10.</param>
        /// <returns>
        /// For a zero timespan: -
        /// When "pad" is false: h:mm (hours greater than 10 will be shown with two digits)
        /// When "pad" is true: hh:mm (first "h" will be a space if hours are less than 10)
        /// </returns>
        static string FormatLongTime(TimeSpan time, bool pad)
        {
            StringBuilder result = new StringBuilder();
            if (time.Ticks == 0)
                result.Append("-");
            else
            {
                if (time.Ticks < 0)
                    result.Append("-");
                else if (time.TotalHours < 10 && time.TotalHours > 0 && pad)
                    result.Append(" ");
                TimeSpan abs = time.Duration();
                if (fraction)
                    result.AppendFormat("{0:0.00}", abs.TotalHours);
                else
                    result.AppendFormat("{0:0}:{1:00}", abs.Hours + 24 * abs.Days, abs.Minutes);
            }
            return result.ToString();
        }

        /// <summary>
        /// Prompts to configure a path based on an existing value.
        /// </summary>
        /// <param name="path">The path as it exists. May include "{MyDocs}" as a placeholder.</param>
        /// <param name="prompt">The human-friendly name of the folder to be used as a cue.</param>
        /// <returns>The correct path as provided by the user.</returns>
        public static string ConfigurePath(string path, string prompt, bool allowNull)
        {
            // Special folder replacements.
            path = path.Replace("{MyDocs}", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            path = path.Replace("{MyPictures}", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
            path = path.Replace("{MachineName}", Environment.MachineName);

            Console.WriteLine("Configure path to {0}:", prompt);
            if (allowNull)
            {
                Console.WriteLine("Type correct value, [Enter] to accept default or type the word \"null\" for null.");
            }
            else
            {
                Console.WriteLine("Type correct value or [Enter] to accept default.");
            }
            if (path != null && path.Length > 0)
            {
                Console.WriteLine(Path.GetFullPath(path));
            }
            else
            {
                Console.WriteLine("[no default]");
            }
            var response = Console.ReadLine();
            if (response.Trim().Length > 0)
            {
                if (allowNull && response.ToLower().Trim() == "null")
                {
                    path = null;
                }
                else
                {
                    path = response;
                }
                Console.WriteLine();
            }
            return path;
        }
    }
}
