using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using AssimilationSoftware.Cuneiform;
using AssimilationSoftware.Maroon.Mappers.Csv;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
using AssimilationSoftware.TimeKeeper.CLI.Options;
using AssimilationSoftware.TimeKeeper.CLI.Properties;
using AssimilationSoftware.TimeKeeper.CLI.Views;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    class Program
    {
        static bool fraction;

        static void Main(string[] args)
        {
            var argverb = string.Empty;
            GeneralOptions argsubs = null;
            var options = new Verbs();
            // 1. If asking for help or command parsing fails, show help.
            if (!Parser.Default.ParseArguments(args, options,
                (verb, subOptions) =>
                {
                    argverb = verb;
                    argsubs = (GeneralOptions)subOptions;
                }))
            {
                Environment.Exit(Parser.DefaultExitCodeFail);
            }

            // 2. If initialising, process that command.
            if (argverb == "init")
            {
                var configOptions = argsubs as ConfigureSubOptions;
                Settings.Default.LocalFile = configOptions.FileName;
                Settings.Default.HolidayFile = configOptions.HolidaysFileName;

                Console.WriteLine();
                Settings.Default.Configured = true;
                Settings.Default.Save();
                return;
            }

            // 3. If not configured at this point, ask for configuration first.

            if (!Settings.Default.Configured)
            {
                Console.WriteLine("Please use the 'init' command to configure first.");
                return;
            }

            // 4. Read configuration and process command.
            var hourstrings = ConfigurationManager.AppSettings["hours"].Split(';', ',');
            var dayhours = new List<float>();
            foreach (var hour in hourstrings)
            {
                dayhours.Add(float.Parse(hour));
            }
            var holmapper = new HolidaysCsvMapper(Settings.Default.HolidayFile);
            var xpec = new ExpectedHoursService(holmapper, dayhours.ToArray());

            switch (argverb)
            {
                case "add-holiday":
                    {
                        var addHolOpts = argsubs as AddHolidayOptions;
                        // Write a new holiday record (or records) to the holidays list.
                        for (var d = addHolOpts.StartDay.Date; d <= (addHolOpts.EndDay ?? addHolOpts.StartDay); d = d.AddDays(1))
                        {
                            // Avoid adding two holidays for the same day.
                            if (xpec.GetExpectedHours(d) > 0)
                            {
                                holmapper.Save(new Holiday { Title = addHolOpts.Name, Date = d, ID = Guid.NewGuid(), WorkHours = addHolOpts.WorkHours });
                            }
                        }
                    }
                    break;
                case "del-holiday":
                    {
                        var delHolOpts = argsubs as DeleteHolidayOptions;
                        // Remove the holiday with the given ID.
                        var found = holmapper.LoadAll().Where(h => h.ID.ToString().ToLower().StartsWith(delHolOpts.ID.ToLower()));
                        // Only perform the deletion if it's a unique match.
                        if (found.Count() == 1)
                        {
                            holmapper.Delete(found.First());
                        }
                    }
                    break;
                case "search-holidays":
                    {
                        var schHolOpts = argsubs as SearchHolidayOptions;
                        var results = holmapper.LoadAll().Where(h => schHolOpts.SearchSpecification.IsSatisfiedBy(h));
                        foreach (var h in results.OrderBy(m => m.Date))
                        {
                            Console.WriteLine("{2}\t{0:yyyy-MM-dd}\t{3}\t{1}", h.Date, h.Title, h.ID.ToString().Substring(0, 8), h.WorkHours);
                        }
                    }
                    break;
                case "flex":
                    {
                        #region Famous Fantastic Flex Report
                        var flexOptions = (FlexOptions)argsubs;
                        // Don't count this week. The end of last week is "one".
                        var endDay = DateTime.Today.GoBackTo(DayOfWeek.Sunday);
                        var startday = endDay.AddDays(-7 * flexOptions.Weeks);
                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        var alltimes = new ViewModel(repository, midweek: endDay, expectedHours: xpec);
                        alltimes.Refresh();
                        var diffTotal = new TimeSpan(0L);
                        var t = new Table
                        {
                            Columns = new List<Column>
                            {
                                new Column { Heading = "Week Ending", Format = "dd/MM/yyyy" },
                                new Column { Heading = "Hours"},
                                new Column { Heading = "Overtime", Alignment = ColumnAlignment.Right }
                            }
                        };
                        var flexTime = alltimes.GetFlexReport(startday, endDay);
                        foreach (var wks in flexTime.FlexTimes.OrderBy(tm => tm.WeekEndDate))
                        {
                            t.Rows.Add(new Row
                            {
                                Data = new List<object>
                            {
                                wks.WeekEndDate,
                                FormatLongTime(wks.WorkedHours),
                                FormatLongTime(wks.FlexTime)
                            }
                            });
                        }
                        // The Big Show - total for all weeks.
                        t.Rows.Add(new Row());
                        t.Rows.Add(new Row("Total", string.Empty, FormatLongTime(flexTime.TotalFlexTime)));

                        Console.WriteLine(t.ToDisplayString());
                        #endregion
                    }
                    break;
                case "weekly":
                    {
                        #region Weekly report
                        var weeklyOptions = (WeeklySubOptions)argsubs;
                        var targetday = DateTime.Today;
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

                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        var alltimes = new ViewModel(repository, midweek: targetday, expectedHours: xpec);

                        // Add (optional) lunch duration.
                        alltimes.Lunch = weeklyOptions.LunchMinutes;

                        var filename = Settings.Default.LocalFile;
                        alltimes.LoadTime();

                        var last_time = alltimes.GetEndTime(targetday.DayOfWeek);

                        if (weeklyOptions.EndAt != 0)
                        {
                            var changetime = weeklyOptions.EndAt;
                            int minutes;
                            var hours = Math.DivRem(changetime, 100, out minutes);
                            alltimes.SetTodayEndTime(hours, minutes);
                        }
                        if (last_time.HasValue && last_time.Value.Date.Equals(DateTime.Today) && !weeklyOptions.Finished)
                        {
                            // Add an "unknown" project for the remaining time.
                            var surplus_proj = (weeklyOptions.FlexOvertime == null ? "???" : weeklyOptions.FlexOvertime);
                            alltimes.SetCurrentWorkProject(surplus_proj, false);
                        }
                        if (weeklyOptions.FlexOvertime != null)
                        {
                            alltimes.DistributeOvertime(weeklyOptions.FlexOvertime);
                        }

                        var sunday = targetday.GoBackTo(DayOfWeek.Sunday);
                        var saturday = targetday.GoForthTo(DayOfWeek.Saturday);
                        // Print the results.
                        if (targetday != DateTime.Today)
                        {
                            Console.WriteLine("Summary for week from {0:dd/MM/yyyy} to {1:dd/MM/yyyy}:", sunday, saturday);
                            Console.WriteLine();
                        }


                        // TODO: Encapsulate into the Timesheet file.
                        // This is, really, just the formatted output of an 8 x N array of time values.
                        // Better to encapsulate the LINQ from the Windows version.

                        // Use two tabs to start the line.
                        var tab = new Table
                        {
                            Columns = new List<Column>
                        {
                            new Column {Heading="Project" },
                            new Column {Heading="Sun", Alignment= ColumnAlignment.Right },
                            new Column {Heading="Mon", Alignment= ColumnAlignment.Right  },
                            new Column {Heading="Tue", Alignment= ColumnAlignment.Right  },
                            new Column {Heading="Wed", Alignment= ColumnAlignment.Right  },
                            new Column {Heading="Thu", Alignment= ColumnAlignment.Right  },
                            new Column {Heading="Fri", Alignment= ColumnAlignment.Right  },
                            new Column {Heading="Sat", Alignment= ColumnAlignment.Right  },
                            new Column {Heading="Total", Alignment= ColumnAlignment.Right  }
                        }
                        };

                        // Start times.
                        if (weeklyOptions.ShowStartAndEnd)
                        {
                            var startrow = new Row();
                            startrow.Data.Add("Start");

                            var endrow = new Row();
                            endrow.Data.Add("End");

                            var breakrow = new Row();
                            breakrow.Data.Add("Breaks");
                            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                            {
                                startrow.Data.Add(string.Format("{0:HH:mm}", alltimes.GetStartTime(day)));
                                endrow.Data.Add(string.Format("{0:HH:mm}", alltimes.GetEndTime(day)));
                                breakrow.Data.Add(FormatLongTime(alltimes.GetBreakTotal(day)));
                            }
                            tab.Rows.Add(startrow);
                            tab.Rows.Add(endrow);
                            tab.Rows.Add(breakrow);
                            tab.Rows.Add(new Row());
                        }
                        foreach (var project in alltimes.Projects)
                        {
                            var row = new Row();
                            if (alltimes.GetTotal(project).Ticks > 0 || project.Equals(weeklyOptions.FlexOvertime))
                            {
                                row.Data.Add(project);
                                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                                {
                                    var entry = alltimes.GetTime(day, project);
                                    row.Data.Add(FormatLongTime(entry));
                                }
                                var projtotal = alltimes.GetTotal(project);
                                row.Data.Add(FormatLongTime(projtotal));
                                tab.Rows.Add(row);
                            }
                        }
                        tab.Rows.Add(new Row());
                        var totalrow = new Row();
                        totalrow.Data.Add("Total");
                        foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                        {
                            var total = alltimes.GetTotal(day);
                            totalrow.Data.Add(FormatLongTime(total));
                        }
                        var weektotal = alltimes.GetTotal();
                        totalrow.Data.Add(FormatLongTime(weektotal));
                        tab.Rows.Add(totalrow);

                        var remain = alltimes.GetRemainingTime();
                        var remainrow = new Row();
                        remainrow.Data.Add("Remaining");
                        var friday = DateTime.Today.GoForthTo(DayOfWeek.Friday);
                        var daysremaining = (friday - DateTime.Today).Days + 1;
                        foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                        {
                            var today = DateTime.Today.DayOfWeek;
                            if (IsWeekend(day))
                            {
                                remainrow.Data.Add("-");
                            }
                            else
                            {
                                remainrow.Data.Add(FormatLongTime(alltimes.GetRemainingTime(day)));
                            }
                        }
                        remainrow.Data.Add(FormatLongTime(remain));
                        tab.Rows.Add(remainrow);
                        tab.MaxWidth = Console.WindowWidth - 2;

                        Console.WriteLine(tab.ToDisplayString());

                        // Write any holiday names that occur in this week.
                        var holidays = holmapper.LoadAll().Where(h => sunday <= h.Date && h.Date <= saturday);
                        foreach (var h in holidays.OrderBy(m => m.Date))
                        {
                            Console.WriteLine($"{h.Date.DayOfWeek}\t\t{h.Title}\t({h.WorkHours})");
                        }

                        if (weeklyOptions.EndAt == 0 && weeklyOptions.WeeksAgo == 0)
                        {
                            // Calculate end of day - final time plus remaining for the day.
                            if (alltimes.GetRemainingTime(DateTime.Today.DayOfWeek).Ticks > 0 && alltimes.GetEndTime(DateTime.Today.DayOfWeek).HasValue)
                            {
                                // Last time + time remaining + flex time debt (if applicable).
                                Console.WriteLine("\nToday can finish at: {0:h:mm tt}", alltimes.GetProjectedEndTime(DateTime.Today.DayOfWeek));
                            }
                        }
                        #endregion
                    }
                    break;
                case "monthly":
                    {
                        #region Monthly report
                        var monthlyOptions = (MonthlySubOptions)argsubs;
                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        var alltimes = new ViewModel(repository, midweek: DateTime.Today, expectedHours: xpec);
                        alltimes.Refresh();
                        // Centre on a calendar month, specified as an option.
                        var SearchStartDate = new DateTime(monthlyOptions.Year, monthlyOptions.Month, 1);
                        // Include the full week from the beginning of the month.
                        while (SearchStartDate.WeekNumber() == SearchStartDate.AddDays(-1).WeekNumber())
                        {
                            SearchStartDate = SearchStartDate.AddDays(-1);
                        }
                        var SearchEndDate = new DateTime(monthlyOptions.Year, monthlyOptions.Month, DateTime.DaysInMonth(monthlyOptions.Year, monthlyOptions.Month));
                        // And include the full final week, too.
                        while (SearchEndDate.WeekNumber() == SearchEndDate.AddDays(1).WeekNumber())
                        {
                            SearchEndDate = SearchEndDate.AddDays(1);
                        }
                        alltimes.SearchSpecification = new MinDateSpecification(SearchStartDate).And(new MaxDateSpecification(SearchEndDate));

                        var monthdata = alltimes.SearchResults.GroupBy(c => new { c.Project, WeekNumber = c.StartTime.WeekNumber() }).Select(g => new { g.Key.Project, Week = g.Key.WeekNumber, Duration = g.Sum(a => a.Duration().Ticks) });

                        if (monthdata.Count() > 0)
                        {
                            var tab = new Table();
                            tab.Columns.Add(new Column { Heading = "Project" });

                            // Header row.
                            foreach (var v in (from i in monthdata select i.Week).Distinct().OrderBy(i => i))
                            {
                                tab.Columns.Add(new Column { Heading = v.ToString(), Alignment = ColumnAlignment.Right });
                            }
                            tab.Columns.Add(new Column { Heading = "Total", Alignment = ColumnAlignment.Right });

                            // Table data.
                            foreach (var i in monthdata.Select(v => v.Project).OrderBy(v => v).Distinct())
                            {
                                var projRow = new Row();
                                projRow.Data.Add(i);
                                foreach (var v in monthdata.Select(k => k.Week).Distinct())
                                {
                                    var d = monthdata.Where(k => k.Project == i && k.Week == v).Select(k => k.Duration);
                                    projRow.Data.Add(FormatLongTime(new TimeSpan(d.Sum())));
                                }
                                projRow.Data.Add(FormatLongTime(new TimeSpan(monthdata.Where(k => k.Project == i).Select(k => k.Duration).Sum())));
                                tab.Rows.Add(projRow);
                            }

                            // Total row.
                            tab.Rows.Add(new Row());
                            var totalrow = new Row();
                            totalrow.Data.Add("Total");
                            foreach (var v in (from i in monthdata select i.Week).Distinct().OrderBy(i => i))
                            {
                                totalrow.Data.Add(FormatLongTime(new TimeSpan(monthdata.Where(k => k.Week == v).Select(k => k.Duration).Sum())));
                            }
                            totalrow.Data.Add(FormatLongTime(new TimeSpan(monthdata.Select(k => k.Duration).Sum())));
                            tab.Rows.Add(totalrow);
                            Console.WriteLine(tab.ToDisplayString());
                        }
                        else
                        {
                            Console.WriteLine("No data to summarise.");
                        }
                        #endregion
                    }
                    break;
                case "quarterly":
                    {
                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        var vm = new ViewModel(repository, midweek: DateTime.Today, expectedHours: xpec);
                        var qo = (QuarterlyOptions)argsubs;
                        var qv = new QuarterlyView
                        {
                            Year = qo.Year,
                            Quarter = qo.Quarter,
                            VM = vm
                        };
                        qv.Run();
                    }
                    break;
                case "search":
                    {
                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        var vm = new ViewModel(repository, xpec);
                        var so = (SearchOptions)argsubs;
                        var sv = new SearchView
                        {
                            Search = so.SearchSpecification,
                            Model = vm
                        };
                        sv.Run();
                    }
                    break;
                case "yearly":
                    {
                        #region Yearly report
                        var yearlyOptions = (YearlySubOptions)argsubs;
                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        var alltimes = new ViewModel(repository, midweek: DateTime.Today, expectedHours: xpec);
                        alltimes.Refresh();
                        var SearchStartDate = new DateTime(yearlyOptions.Year, 1, 1);
                        var SearchEndDate = new DateTime(yearlyOptions.Year, 12, 31);
                        alltimes.SearchSpecification = new MinDateSpecification(SearchStartDate).And(new MaxDateSpecification(SearchEndDate));

                        // TODO: Summarise year by client or project, depending on an option.
                        var yeardata = alltimes.SearchResults.GroupBy(c => new { c.Project, Quarter = ((c.StartTime.Month - 1) / 3) + 1 }).Select(g => new { g.Key.Project, g.Key.Quarter, Duration = g.Sum(a => a.Duration().Ticks) });

                        if (yeardata.Count() > 0)
                        {
                            var tab = new Table
                            {
                                Columns = new List<Column> {
                                new Column { Heading="Project" }
                            }
                            };
                            // Header row.
                            foreach (var v in (from i in yeardata select i.Quarter).Distinct().OrderBy(i => i))
                            {
                                tab.Columns.Add(new Column { Heading = string.Format("Q{0}", v), Alignment = ColumnAlignment.Right });
                            }
                            tab.Columns.Add(new Column { Heading = "Total", Alignment = ColumnAlignment.Right });

                            // Table data.
                            foreach (var i in yeardata.Select(v => v.Project).OrderBy(v => v).Distinct())
                            {
                                var row = new Row();
                                row.Data.Add(i);
                                foreach (var v in yeardata.Select(k => k.Quarter).Distinct())
                                {
                                    var d = yeardata.Where(k => k.Project == i && k.Quarter == v).Select(k => k.Duration);
                                    row.Data.Add(FormatLongTime(new TimeSpan(d.Sum())));
                                }
                                row.Data.Add(FormatLongTime(new TimeSpan(yeardata.Where(k => k.Project == i).Select(k => k.Duration).Sum())));
                                tab.Rows.Add(row);
                            }

                            // Total row.
                            tab.Rows.Add(new Row());
                            var totalrow = new Row();
                            totalrow.Data.Add("Total");
                            foreach (var v in (from i in yeardata select i.Quarter).Distinct().OrderBy(i => i))
                            {
                                totalrow.Data.Add(FormatLongTime(new TimeSpan(yeardata.Where(k => k.Quarter == v).Select(k => k.Duration).Sum())));
                            }
                            totalrow.Data.Add(FormatLongTime(new TimeSpan(yeardata.Select(k => k.Duration).Sum())));
                            tab.Rows.Add(totalrow);
                            Console.WriteLine(tab.ToDisplayString());
                        }
                        else
                        {
                            Console.WriteLine("No data to summarise.");
                        }
                        #endregion
                    }
                    break;
                case "commit":
                    {
                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        // TODO: Check for conflicts.
                        repository.FindAll();
                        repository.CommitChanges();
                        // TODO: Report number of changes committed.
                    }
                    break;
                case "import":
                    {
                        var repository = new MergeDiskRepository<TimeLogEntry>(
                            new TimeLogCsvMapper(Settings.Default.LocalFile),
                            Path.GetDirectoryName(Settings.Default.LocalFile));
                        var importer = new CsvImporter(((ImportOptions)argsubs).FileName);
                        try
                        {
                            var i = 0;
                            foreach (var t in importer.LoadAll())
                            {
                                repository.Create(t);
                                i++;
                            }

                            repository.SaveChanges();
                            Console.WriteLine($"{i} record(s) imported.");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Error while importing:");
                            Console.WriteLine(ex.Message);
                        }

                        break;
                    }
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
        static string FormatLongTime(TimeSpan time)
        {
            var result = new StringBuilder();
            if (time.Ticks == 0)
                result.Append("-");
            else
            {
                if (time.Ticks < 0)
                {
                    result.Append("-");
                }
                else if (time.TotalHours < 10 && time.TotalHours > 0)
                {
                    result.Append(" ");
                }
                var abs = time.Duration();
                if (fraction)
                    result.AppendFormat("{0:0.00}", abs.TotalHours);
                else
                    result.AppendFormat("{0:0}:{1:00}", abs.Hours + 24 * abs.Days, abs.Minutes);
            }
            return result.ToString();
        }
    }
}
