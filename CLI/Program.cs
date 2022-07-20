using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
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
using static System.Console;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    class Program
    {
        static bool _fraction;

        static int Main(string[] args)
        {
            if (Settings.Default.UpgradeRequired)
            {
                Settings.Default.Upgrade();
                Settings.Default.UpgradeRequired = false;
                Settings.Default.Save();
            }

            if (!Settings.Default.Configured)
            {
                return Parser.Default.ParseArguments<ConfigureSubOptions>(args)
                    .MapResult(Initialise, errs => 1);
            }

            // Read configuration and process command.
            var dayhours = ConfigurationManager.AppSettings["hours"].Split(';', ',').Select(h => decimal.Parse(h));
            var dayWfh = ConfigurationManager.AppSettings["wfh"].Split(';', ',').Select(w => bool.Parse(w));
            var holmapper = new HolidaysCsvMapper(Settings.Default.HolidayFile);
            var xpec = new ExpectedHoursService(holmapper, dayhours.ToArray(), dayWfh.ToArray());
            var repository = new MergeDiskRepository<TimeLogEntry>(new TimeLogCsvMapper(Settings.Default.LocalFile), Path.GetDirectoryName(Settings.Default.LocalFile));

            return Parser.Default.ParseArguments<ConfigureSubOptions, AddHolidayOptions, AddWfhOptions, DeleteHolidayOptions, SearchHolidayOptions
                , FlexOptions, WeeklySubOptions, MonthlySubOptions, QuarterlyOptions, SearchOptions, YearlySubOptions, CommitOptions, ImportOptions>(args)
                .MapResult(
                (ConfigureSubOptions opts) => Initialise(opts),
                (AddHolidayOptions opts) => AddHoliday(opts, xpec),
                (AddWfhOptions opts) => AddWfh(opts, xpec),
                (DeleteHolidayOptions opts) => Process("del-holiday", opts, xpec, repository, holmapper),
                (SearchHolidayOptions opts) => Process("search-holidays", opts, xpec, repository, holmapper),
                (FlexOptions opts) => Process("flex", opts, xpec, repository, holmapper),
                (WeeklySubOptions opts) => Process("weekly", opts, xpec, repository, holmapper),
                (MonthlySubOptions opts) => Process("monthly", opts, xpec, repository, holmapper),
                (QuarterlyOptions opts) => Process("quarterly", opts, xpec, repository, holmapper),
                (SearchOptions opts) => Process("search", opts, xpec, repository, holmapper),
                (YearlySubOptions opts) => Process("yearly", opts, xpec, repository, holmapper),
                (CommitOptions opts) => Process("commit", opts, xpec, repository, holmapper),
                (ImportOptions opts) => Process("import", opts, xpec, repository, holmapper),
                errs => 1);
        }

        public static int AddHoliday(AddHolidayOptions addHolOpts, ExpectedHoursService xpec)
        {
            // Write a new holiday record (or records) to the holidays list.
            {
                for (var d = addHolOpts.StartDay.Date; d <= (addHolOpts.EndDay ?? addHolOpts.StartDay); d = d.AddDays(1))
                {
                    xpec.SetExpectedHoursOverride(addHolOpts.Name, d, addHolOpts.WorkHours, addHolOpts.WorkedFromHome);
                }
            }
            CheckPause(addHolOpts);
            return 0;
        }

        public static int AddWfh(AddWfhOptions addWfhOpts, ExpectedHoursService xpec)
        {
            for (var d = addWfhOpts.StartDay.Date;
                d <= (addWfhOpts.EndDay ?? addWfhOpts.StartDay);
                d = d.AddDays(1))
            {
                xpec.SetWfh(d, !addWfhOpts.RemoveWfhFlag);
            }
            CheckPause(addWfhOpts);
            return 0;
        }

        public static int Process(string argverb, GeneralOptions argsubs, ExpectedHoursService xpec, MergeDiskRepository<TimeLogEntry> repository, HolidaysCsvMapper holmapper) 
        { 
            switch (argverb)
            {
                case "del-holiday":
                    {
                        var delHolOpts = argsubs as DeleteHolidayOptions;
                        // Remove the holiday with the given ID.
                        var found = holmapper.LoadAll().Where(h => delHolOpts != null && h.ID.ToString().ToLower().StartsWith(delHolOpts.ID.ToLower())).ToArray();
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
                        var results = holmapper.LoadAll().Where(h => schHolOpts != null && schHolOpts.SearchSpecification.IsSatisfiedBy(h));
                        foreach (var h in results.OrderBy(m => m.Date))
                        {
                            var wfhTag = h.WorkedFromHome ? "(WFH)" : "";
                            WriteLine($"{h.ID.ToString().Substring(0, 8)}\t{h.Date.DayOfWeek.ToString().Substring(0,3)}\t{h.Date:yyyy-MM-dd}\t{h.WorkHours:0.00}\t{wfhTag}\t{h.Title}");
                        }
                    }
                    break;
                case "flex":
                    {
                        #region Famous Fantastic Flex Report
                        var flexOptions = (FlexOptions)argsubs;
                        // Don't count this week. The end of last week is "one".
                        var endDay = DateTime.Today.GoBackTo(DayOfWeek.Sunday);
                        var startday = flexOptions.StartDate ?? endDay.AddDays(-7 * flexOptions.Weeks);
                        var alltimes = new ViewModel(repository, midweek: endDay, expectedHours: xpec);
                        alltimes.Refresh();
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
                                wks.WorkedHours.FormatLongTime(_fraction),
                                wks.FlexTime.FormatLongTime(_fraction)
                            }
                            });
                        }
                        // The Big Show - total for all weeks.
                        t.Rows.Add(new Row());
                        t.Rows.Add(new Row("Total", string.Empty, flexTime.TotalFlexTime.FormatLongTime(_fraction)));

                        WriteLine(t.ToDisplayString());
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
                            WriteLine("Parse error: can't go back {0} weeks.", weeklyOptions.WeeksAgo);
                        }
                        _fraction = weeklyOptions.Decimal;

                        var alltimes = new ViewModel(repository, midweek: targetday, expectedHours: xpec);

                        // Add (optional) lunch duration.

                        alltimes.LoadTime();

                        if (weeklyOptions.EndAt != 0)
                        {
                            var changetime = weeklyOptions.EndAt;
                            int minutes;
                            var hours = Math.DivRem(changetime, 100, out minutes);
                            alltimes.SetTodayEndTime(hours, minutes);
                        }
                        if (weeklyOptions.FlexOvertime)
                        {
                            alltimes.DistributeOvertime();
                        }

                        var sunday = targetday.GoBackTo(DayOfWeek.Sunday);
                        var saturday = targetday.GoForthTo(DayOfWeek.Saturday);
                        // Print the results.
                        if (targetday != DateTime.Today)
                        {
                            WriteLine("Summary for week from {0:dd/MM/yyyy} to {1:dd/MM/yyyy}:", sunday, saturday);
                            WriteLine();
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
                                breakrow.Data.Add(alltimes.GetBreakTotal(day).FormatLongTime(_fraction));
                            }
                            tab.Rows.Add(startrow);
                            tab.Rows.Add(endrow);
                            tab.Rows.Add(breakrow);
                            tab.Rows.Add(new Row());
                        }
                        foreach (var project in alltimes.Projects)
                        {
                            var row = new Row();
                            if (alltimes.GetTotal(project).Ticks > 0)
                            {
                                row.Data.Add(project);
                                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                                {
                                    var entry = alltimes.GetTime(day, project);
                                    row.Data.Add(entry.FormatLongTime(_fraction));
                                }
                                var projtotal = alltimes.GetTotal(project);
                                row.Data.Add(projtotal.FormatLongTime(_fraction));
                                tab.Rows.Add(row);
                            }
                        }
                        tab.Rows.Add(new Row());
                        var totalrow = new Row();
                        totalrow.Data.Add("Total");
                        foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                        {
                            var total = alltimes.GetTotal(day);
                            totalrow.Data.Add(total.FormatLongTime(_fraction));
                        }
                        var weektotal = alltimes.GetTotal();
                        totalrow.Data.Add(weektotal.FormatLongTime(_fraction));
                        tab.Rows.Add(totalrow);

                        var remain = alltimes.GetRemainingTime();
                        var remainrow = new Row();
                        remainrow.Data.Add("Remaining");
                        var expectedRow = new Row();
                        expectedRow.Data.Add("Expected");
                        var wfhRow = new Row("WFH");
                        foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                        {
                            if (IsWeekend(day))
                            {
                                remainrow.Data.Add("-");
                                expectedRow.Data.Add("-");
                                wfhRow.Data.Add(" ");
                            }
                            else
                            {
                                remainrow.Data.Add(alltimes.GetRemainingTime(day).FormatLongTime(_fraction));
                                expectedRow.Data.Add(alltimes.GetExpectedHours(day).FormatLongTime(_fraction));
                                wfhRow.Data.Add(xpec.GetExpectedWfh(targetday, day) ? "WFH" : " ");
                            }
                        }
                        expectedRow.Data.Add(alltimes.GetExpectedHours(sunday, saturday).FormatLongTime(_fraction));
                        tab.Rows.Add(expectedRow);
                        remainrow.Data.Add(remain.FormatLongTime(_fraction));
                        tab.Rows.Add(remainrow);
                        tab.Rows.Add(wfhRow);
                        tab.MaxWidth = Console.WindowWidth - 2;

                        WriteLine(tab.ToDisplayString());

                        // Write any holiday names that occur in this week.
                        var holidays = holmapper.LoadAll().Where(h => sunday <= h.Date && h.Date <= saturday).OrderBy(m => m.Date);
                        foreach (var h in holidays)
                        {
                            WriteLine($"{h.Date.DayOfWeek,-9}\t{h.Title,-20}");
                        }

                        if (weeklyOptions.EndAt == 0 && weeklyOptions.WeeksAgo == 0)
                        {
                            // Calculate end of day - final time plus remaining for the day.
                            if (alltimes.GetRemainingTime(DateTime.Today.DayOfWeek).Ticks > 0 && alltimes.GetEndTime(DateTime.Today.DayOfWeek).HasValue)
                            {
                                // Last time + time remaining + flex time debt (if applicable).
                                WriteLine("\nToday can finish at: {0:h:mm tt}", alltimes.GetProjectedEndTime(DateTime.Today.DayOfWeek));
                            }
                        }
                        #endregion
                    }
                    break;
                case "monthly":
                    {
                        #region Monthly report
                        var monthlyOptions = (MonthlySubOptions)argsubs;
                        var alltimes = new ViewModel(repository, midweek: DateTime.Today, expectedHours: xpec);
                        alltimes.Refresh();
                        // Centre on a calendar month, specified as an option.
                        var searchStartDate = new DateTime(monthlyOptions.Year, monthlyOptions.Month, 1);
                        // Include the full week from the beginning of the month.
                        while (searchStartDate.WeekNumber() == searchStartDate.AddDays(-1).WeekNumber())
                        {
                            searchStartDate = searchStartDate.AddDays(-1);
                        }
                        var searchEndDate = new DateTime(monthlyOptions.Year, monthlyOptions.Month, DateTime.DaysInMonth(monthlyOptions.Year, monthlyOptions.Month));
                        // And include the full final week, too.
                        while (searchEndDate.WeekNumber() == searchEndDate.AddDays(1).WeekNumber())
                        {
                            searchEndDate = searchEndDate.AddDays(1);
                        }
                        alltimes.SearchSpecification = new MinDateSpecification(searchStartDate).And(new MaxDateSpecification(searchEndDate));

                        var monthData = alltimes.SearchResults.GroupBy(c => new { c.Project, WeekNumber = c.StartTime.WeekNumber() }).Select(g => new { g.Key.Project, Week = g.Key.WeekNumber, Duration = g.Sum(a => a.Duration().Ticks) }).ToArray();

                        if (monthData.Any())
                        {
                            var tab = new Table();
                            tab.Columns.Add(new Column { Heading = "Project" });

                            // Header row.
                            foreach (var v in (from i in monthData select i.Week).Distinct().OrderBy(i => i))
                            {
                                tab.Columns.Add(new Column { Heading = v.ToString(), Alignment = ColumnAlignment.Right });
                            }
                            tab.Columns.Add(new Column { Heading = "Total", Alignment = ColumnAlignment.Right });

                            // Table data.
                            foreach (var i in monthData.Select(v => v.Project).OrderBy(v => v).Distinct())
                            {
                                var projRow = new Row();
                                projRow.Data.Add(i);
                                foreach (var v in monthData.Select(k => k.Week).Distinct())
                                {
                                    var d = monthData.Where(k => k.Project == i && k.Week == v).Select(k => k.Duration);
                                    projRow.Data.Add(new TimeSpan(d.Sum()).FormatLongTime(_fraction));
                                }
                                projRow.Data.Add(new TimeSpan(monthData.Where(k => k.Project == i).Select(k => k.Duration).Sum()).FormatLongTime(_fraction));
                                tab.Rows.Add(projRow);
                            }

                            // Total row.
                            tab.Rows.Add(new Row());
                            var totalrow = new Row();
                            totalrow.Data.Add("Total");
                            foreach (var v in (from i in monthData select i.Week).Distinct().OrderBy(i => i))
                            {
                                totalrow.Data.Add(new TimeSpan(monthData.Where(k => k.Week == v).Select(k => k.Duration).Sum()).FormatLongTime(_fraction));
                            }
                            totalrow.Data.Add(new TimeSpan(monthData.Select(k => k.Duration).Sum()).FormatLongTime(_fraction));
                            tab.Rows.Add(totalrow);
                            WriteLine(tab.ToDisplayString());
                        }
                        else
                        {
                            WriteLine("No data to summarise.");
                        }
                        #endregion
                    }
                    break;
                case "quarterly":
                    {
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
                        var vm = new ViewModel(repository, xpec);
                        var so = (SearchOptions)argsubs;
                        var sv = new SearchView
                        {
                            Search = so.GetSearchSpecification(xpec),
                            Model = vm
                        };
                        sv.Run();
                    }
                    break;
                case "yearly":
                    {
                        #region Yearly report
                        var yearlyOptions = (YearlySubOptions)argsubs;
                        var alltimes = new ViewModel(repository, midweek: DateTime.Today, expectedHours: xpec);
                        alltimes.Refresh();
                        var searchStartDate = new DateTime(yearlyOptions.Year, 1, 1);
                        var searchEndDate = new DateTime(yearlyOptions.Year, 12, 31);
                        alltimes.SearchSpecification = new MinDateSpecification(searchStartDate).And(new MaxDateSpecification(searchEndDate));

                        // TODO: Summarise year by client or project, depending on an option.
                        var yeardata = alltimes.SearchResults.GroupBy(c => new { c.Project, Quarter = ((c.StartTime.Month - 1) / 3) + 1 }).Select(g => new { g.Key.Project, g.Key.Quarter, Duration = g.Sum(a => a.Duration().Ticks) }).ToArray();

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
                                    row.Data.Add(new TimeSpan(d.Sum()).FormatLongTime(_fraction));
                                }
                                row.Data.Add(new TimeSpan(yeardata.Where(k => k.Project == i).Select(k => k.Duration).Sum()).FormatLongTime(_fraction));
                                tab.Rows.Add(row);
                            }

                            // Total row.
                            tab.Rows.Add(new Row());
                            var totalrow = new Row();
                            totalrow.Data.Add("Total");
                            foreach (var v in (from i in yeardata select i.Quarter).Distinct().OrderBy(i => i))
                            {
                                totalrow.Data.Add(new TimeSpan(yeardata.Where(k => k.Quarter == v).Select(k => k.Duration).Sum()).FormatLongTime(_fraction));
                            }
                            totalrow.Data.Add(new TimeSpan(yeardata.Select(k => k.Duration).Sum()).FormatLongTime(_fraction));
                            tab.Rows.Add(totalrow);
                            WriteLine(tab.ToDisplayString());
                        }
                        else
                        {
                            WriteLine("No data to summarise.");
                        }
                        #endregion
                    }
                    break;
                case "commit":
                    {
                        // TODO: Check for conflicts.
                        repository.FindAll();
                        var committedCount = repository.CommitChanges();
                        WriteLine($"{committedCount} change(s) committed.");
                    }
                    break;
                case "import":
                    {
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
                            WriteLine($"{i} record(s) imported.");
                        }
                        catch (Exception ex)
                        {
                            WriteLine("Error while importing:");
                            WriteLine(ex.Message);
                        }

                        break;
                    }
            }

            CheckPause(argsubs);
            return 0;
        }

        private static void CheckPause(GeneralOptions argsubs)
        {
            if (argsubs.PauseAtEnd)
            {
                WriteLine("Press a key to exit.");
                Console.ReadKey();
            }
        }

        private static int Initialise(ConfigureSubOptions configOptions)
        {
            Settings.Default.LocalFile = configOptions.FileName;
            Settings.Default.HolidayFile = configOptions.HolidaysFileName;

            WriteLine();
            Settings.Default.Configured = true;
            Settings.Default.Save();
            return 0;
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
    }
}
