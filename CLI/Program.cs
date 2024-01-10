using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Reflection;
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
        static IEnumerable<decimal> _dayHours;
        static IEnumerable<bool> _dayWfh;
        static HolidaysCsvMapper _holmapper;
        static WorkPatternCsvMapper _workPatternMapper;
        static ExpectedHoursService _xpec;
        static MergeDiskRepository<TimeLogEntry> _repository;

        static void Main(string[] args)
        {
            if (Settings.Default.UpgradeRequired)
            {
                Settings.Default.Upgrade();
                Settings.Default.UpgradeRequired = false;
                Settings.Default.Save();
            }

            if (!Settings.Default.Configured)
            {
                Parser.Default.ParseArguments<ConfigureSubOptions>(args)
                    .MapResult(Initialise, errs => 1);
            }

            // Process commands. Configuration is lazy-loaded as needed.
            var types = Assembly.GetExecutingAssembly().GetTypes().Where(t => t.GetCustomAttribute<VerbAttribute>() != null).ToArray();
            Parser.Default.ParseArguments(args, types)
                .WithParsed<ConfigureSubOptions>(opts => Initialise(opts))
                .WithParsed<AddHolidayOptions>(opts => AddHoliday(opts, XPec))
                .WithParsed<AddWfhOptions>(opts => AddWfh(opts, XPec))
                .WithParsed<DeleteHolidayOptions>(opts => DelHoliday(opts, HolMapper))
                .WithParsed<SearchHolidayOptions>(opts => SearchHolidays(opts, HolMapper))
                .WithParsed<FlexOptions>(opts => ShowFlexTime(opts, XPec, Repository))
                .WithParsed<WeeklySubOptions>(opts => WeeklyReport(opts, XPec, Repository, HolMapper))
                .WithParsed<MonthlySubOptions>(opts => MonthlyReport(opts, XPec, Repository))
                .WithParsed<QuarterlyOptions>(opts => QuarterlyReport(opts, XPec, Repository))
                .WithParsed<SearchOptions>(opts => Search(opts, XPec, Repository))
                .WithParsed<YearlySubOptions>(opts => YearlyReport(opts, XPec, Repository))
                .WithParsed<CommitOptions>(opts => CommitChanges(opts, Repository))
                .WithParsed<ImportOptions>(opts => Import(opts, Repository))
                .WithParsed<AddWorkPatternOptions>(opts => AddWorkPattern(opts, XPec))
                .WithParsed<DeleteWorkPatternOptions>(opts => DelWorkPattern(opts, WorkPatternMapper))
                .WithParsed<SearchWorkPatternsOptions>(opts => SearchWorkPatterns(opts, WorkPatternMapper))
                .WithParsed<UpdateWorkPatternOptions>(opts => UpdateWorkPattern(opts, XPec))
                .WithNotParsed(errs => HandleErrors(errs));
        }

        private static int HandleErrors(object errs)
        {
            return 1;
        }

        static IEnumerable<decimal> DayHours => _dayHours ?? (_dayHours = ConfigurationManager.AppSettings["hours"].Split(';', ',').Select(h => decimal.Parse(h)));
        static IEnumerable<bool> DayWfh => _dayWfh ?? (_dayWfh = ConfigurationManager.AppSettings["wfh"].Split(';', ',').Select(w => bool.Parse(w)));
        static HolidaysCsvMapper HolMapper => _holmapper ?? (_holmapper = new HolidaysCsvMapper(Path.Combine(Settings.Default.FilePath, "holidays.csv")));
        static WorkPatternCsvMapper WorkPatternMapper = _workPatternMapper ?? (_workPatternMapper = new WorkPatternCsvMapper(Path.Combine(Settings.Default.FilePath, "workpatterns.csv")));
        static ExpectedHoursService XPec => _xpec ?? (_xpec = new ExpectedHoursService(HolMapper, WorkPatternMapper));
        static MergeDiskRepository<TimeLogEntry> Repository => _repository ?? (_repository = new MergeDiskRepository<TimeLogEntry>(new TimeLogCsvMapper(Path.Combine(Settings.Default.FilePath, "time.csv")), Settings.Default.FilePath));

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

        public static int AddWorkPattern(AddWorkPatternOptions options, ExpectedHoursService xpec)
        {
            xpec.AddWorkPattern(options.StartDay, options.EndDay, options.Name,
                options.WorkHours.Split(',').Select(h => decimal.Parse(h)).ToArray(),
                options.WorkFromHome.Split(',').Select(w => bool.Parse(w)).ToArray());
            CheckPause(options);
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

        public static int DelHoliday(DeleteHolidayOptions delHolOpts, HolidaysCsvMapper holmapper)
        {
            // Remove the holiday with the given ID.
            var found = holmapper.LoadAll().Where(h => delHolOpts != null && h.ID.ToString().ToLower().StartsWith(delHolOpts.ID.ToLower())).ToArray();
            // Only perform the deletion if it's a unique match.
            if (found.Count() == 1)
            {
                holmapper.Delete(found.First());
            }
            CheckPause(delHolOpts);
            return 0;
        }

        public static int DelWorkPattern(DeleteWorkPatternOptions options, WorkPatternCsvMapper mapper)
        {
            var found = mapper.LoadAll().Where(w => options != null && w.ID.ToString().ToLower().StartsWith(options.ID.ToLower()));
            if (found.Count() == 1)
            {
                mapper.Delete(found.First());
            }
            CheckPause(options);
            return 0;
        }

        public static int SearchHolidays(SearchHolidayOptions schHolOpts, HolidaysCsvMapper holmapper)
        {
            var results = holmapper.LoadAll().Where(h => schHolOpts != null && schHolOpts.SearchSpecification.IsSatisfiedBy(h));
            foreach (var h in results.OrderBy(m => m.Date))
            {
                var wfhTag = h.WorkedFromHome ? "(WFH)" : "";
                WriteLine($"{h.ID.ToString().Substring(0, 8)}\t{h.Date.DayOfWeek.ToString().Substring(0, 3)}\t{h.Date:yyyy-MM-dd}\t{h.WorkHours:0.00}\t{wfhTag}\t{h.Title}");
            }
            CheckPause(schHolOpts);
            return 0;
        }

        private static int SearchWorkPatterns(SearchWorkPatternsOptions opts, WorkPatternCsvMapper workPatternMapper)
        {
            if (opts == null) return 1;
            var results = workPatternMapper.LoadAll().Where(p => opts.Specification.IsSatisfiedBy(p));
            foreach (var p in results.OrderBy(v => v.StartDate))
            {
                WriteLine();
                Write($"{p.Name} ({p.ID.ToString().Substring(0, 8)})\tApplies from {p.StartDate:yyyy-MM-dd}");
                if (p.EndDate.HasValue) WriteLine($" to {p.EndDate:yyyy-MM-dd}");
                else WriteLine();

                var tab = new Table
                {
                    Columns = new List<Column>
                        {
                            new Column {Heading="" },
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
                tab.MaxWidth = Console.WindowWidth - 2;

                var hours = new Row("Expected");
                var wfh = new Row("WFH");
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    hours.Data.Add(TimeSpan.FromHours((double)p.DefaultHours[day]).FormatLongTime(_fraction));
                    wfh.Data.Add(p.DefaultWfh[day] ? "WFH" : " ");
                }
                tab.Rows.Add(hours);
                tab.Rows.Add(wfh);

                WriteLine(tab.ToDisplayString());
                WriteLine();
            }
            CheckPause(opts);
            return 0;
        }

        private static int UpdateWorkPattern(UpdateWorkPatternOptions opts, ExpectedHoursService hoursService)
        {
            if (opts == null) return 1;
            hoursService.UpdateWorkPattern(opts.ID, opts.StartDay, opts.EndDay, opts.ClearEndDate, opts.Name,
                opts.WorkHours?.Split(',').Select(h => decimal.Parse(h)).ToArray(),
                opts.WorkFromHome?.Split(',').Select(w => bool.Parse(w)).ToArray());
            CheckPause(opts);
            return 0;
        }

        public static int ShowFlexTime(FlexOptions flexOptions, ExpectedHoursService xpec, MergeDiskRepository<TimeLogEntry> repository)
        {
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
            CheckPause(flexOptions);
            return 0;
        }

        public static int WeeklyReport(WeeklySubOptions weeklyOptions, ExpectedHoursService xpec, MergeDiskRepository<TimeLogEntry> repository, HolidaysCsvMapper holmapper)
        {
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
            CheckPause(weeklyOptions);
            return 0;
        }

        public static int MonthlyReport(MonthlySubOptions monthlyOptions, ExpectedHoursService xpec, MergeDiskRepository<TimeLogEntry> repository)
        {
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
            CheckPause(monthlyOptions);
            return 0;
        }

        public static int QuarterlyReport(QuarterlyOptions qo, ExpectedHoursService xpec, MergeDiskRepository<TimeLogEntry> repository)
        {
            var vm = new ViewModel(repository, midweek: DateTime.Today, expectedHours: xpec);
            var qv = new QuarterlyView
            {
                Year = qo.Year,
                Quarter = qo.Quarter,
                VM = vm
            };
            qv.Run();
            CheckPause(qo);
            return 0;
        }

        public static int Search(SearchOptions so, ExpectedHoursService xpec, MergeDiskRepository<TimeLogEntry> repository)
        {
            var vm = new ViewModel(repository, xpec);
            var sv = new SearchView
            {
                Search = so.GetSearchSpecification(xpec),
                Model = vm
            };
            sv.Run();
            CheckPause(so);
            return 0;
        }

        public static int YearlyReport(YearlySubOptions yearlyOptions, ExpectedHoursService xpec, MergeDiskRepository<TimeLogEntry> repository)
        {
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
            CheckPause(yearlyOptions);
            return 0;
        }

        public static int CommitChanges(CommitOptions argsubs, MergeDiskRepository<TimeLogEntry> repository)
        {
            // TODO: Check for conflicts.
            repository.FindAll();
            var committedCount = repository.CommitChanges();
            WriteLine($"{committedCount} change(s) committed.");
            CheckPause(argsubs);
            return 0;
        }

        public static int Import(ImportOptions argsubs, MergeDiskRepository<TimeLogEntry> repository)
        {
            var importer = new CsvImporter(argsubs.FileName);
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
            Settings.Default.FilePath = configOptions.DataFilePath;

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
