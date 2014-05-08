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
            string argverb = string.Empty;
            GeneralOptions argsubs = null;
            var options = new Options();
            if (!CommandLine.Parser.Default.ParseArguments(args, options,
                (verb, subOptions) =>
                {
                    argverb = verb;
                    argsubs = (GeneralOptions)subOptions;
                }))
            {
                Environment.Exit(CommandLine.Parser.DefaultExitCodeFail);
            }

            if (!Settings.Default.Configured || argverb == "configure")
            {
                if (argsubs is ConfigureSubOptions)
                {
                    var configOptions = (ConfigureSubOptions)argsubs;
                    Settings.Default.LocalFile = ConfigurePath(configOptions.FileName, "Configure path to time log file", false);
                }
                else
                {
                    Settings.Default.LocalFile = ConfigurePath(Settings.Default.LocalFile, "Configure path to tile log file", false);
                }

                Console.WriteLine();
                Settings.Default.Configured = true;
                Settings.Default.Save();
                return;
            }

            switch (argverb)
            {
                case "help":
                    Console.WriteLine(options.GetUsage("configure"));
                    break;
                case "weekly":
                    var weeklyOptions = (WeeklySubOptions)argsubs;
                    DateTime targetday = DateTime.Today;
                    // Read an argument from the command line and go back that number of weeks.
                    try
                    {
                        targetday = targetday.AddDays(-7 * weeklyOptions.WeeksAgo);
                    }
                    catch (Exception)
                    {
                        Console.WriteLine("Parse error: can't go back {0} weeks.", weeklyOptions.WeeksAgo);
                    }
                    fraction = weeklyOptions.Decimal;

                    string[] hourstrings = System.Configuration.ConfigurationManager.AppSettings["hours"].Split(';', ',');
                    List<float> dayhours = new List<float>();
                    foreach (string hour in hourstrings)
                    {
                        dayhours.Add(float.Parse(hour));
                    }
                    ViewModel alltimes = new ViewModel(targetday, dayhours.ToArray());

                    // Add (optional) lunch duration.
                    alltimes.Lunch = weeklyOptions.LunchMinutes;

                    string filename = Settings.Default.LocalFile;
                    var mapper = new AssimilationSoftware.PimData.Mappers.TimeLogEntryDiskMapper(filename);
                    alltimes.Mapper = mapper;
                    alltimes.LoadTime();

                    DateTime? last_time = alltimes.GetEndTime(targetday.DayOfWeek);

                    if (weeklyOptions.EndAt != 0)
                    {
                        int changetime = weeklyOptions.EndAt;
                        int minutes;
                        int hours = Math.DivRem(changetime, 100, out minutes);
                        alltimes.SetTodayEndTime(hours, minutes);
                        Console.WriteLine("Calculating end of day at {0}", alltimes.GetEndTime(DateTime.Today.DayOfWeek));
                    }
                    if (weeklyOptions.LunchMinutes != 0)
                    {
                        Console.WriteLine("Including {0} minute lunch break.", weeklyOptions.LunchMinutes);
                    }
                    if (last_time.HasValue && last_time.Value.Date.Equals(DateTime.Today))
                    {
                        // Add an "unknown" project for the remaining time.
                        string surplus_proj = (weeklyOptions.FlexOvertime == null ? "???" : weeklyOptions.FlexOvertime);
                        alltimes.SetCurrentWorkProject(surplus_proj);
                    }
                    if (weeklyOptions.FlexOvertime != null)
                    {
                        alltimes.DistributeOvertime(weeklyOptions.FlexOvertime);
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


                    // TODO: Encapsulate into the Timesheet file.
                    // This is, really, just the formatted output of an 8 x N array of time values.
                    // Better to encapsulate the LINQ from the Windows version.

                    // Use two tabs to start the line.
                    Console.Write("\t");
                    foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                    {
                        Console.Write("\t{0}", day.ToString().Substring(0, 3));
                    }
                    Console.WriteLine("\tTotal");
                    // Start times.
                    if (weeklyOptions.ShowStartAndEnd)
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
                        if (alltimes.GetTotal(project).Ticks > 0 || project.Equals(weeklyOptions.FlexOvertime))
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
                    TimeSpan remain = alltimes.GetRemainingTime();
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
                            Console.Write("{0}\t", FormatLongTime(alltimes.GetRemainingTime(day), false));
                        }
                    }
                    Console.WriteLine("{0}", FormatLongTime(remain, true));

                    if (weeklyOptions.EndAt == 0 && weeklyOptions.WeeksAgo == 0)
                    {
                        // Calculate end of day - final time plus remaining for the day.
                        if (alltimes.GetRemainingTime(DateTime.Today.DayOfWeek).Ticks > 0 && alltimes.GetEndTime(DateTime.Today.DayOfWeek).HasValue)
                        {
                            // Last time + time remaining + lunch (if applicable) + flex time debt (if applicable).
                            // TODO: Only count flex time if specified.
                            // Omitting the .GetOvertime() call only tells the current time.
                            DateTime endtoday = alltimes.GetEndTime(DateTime.Today.DayOfWeek).Value + new TimeSpan(0, weeklyOptions.LunchMinutes, 0) + alltimes.GetRemainingTime(DateTime.Today.DayOfWeek);
                            Console.WriteLine("\nToday can finish at: {0}", endtoday);
                        }
                    }
                    break;
            }

            if (argsubs.PauseAtEnd)
            {
                Console.WriteLine("Press a key to exit.");
                Console.ReadKey();
            }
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
