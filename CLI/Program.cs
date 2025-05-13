using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Reflection;
using AssimilationSoftware.Maroon.Interfaces;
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
using Spectre.Console;
using Spectre.Console.Rendering;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;

namespace AssimilationSoftware.TimeKeeper.CLI
{
    class Program
    {
        static bool _fraction;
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
                .WithParsed<DeleteTimeLogOptions>(opts => DeleteTimeLog(opts, Repository))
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

        static HolidaysCsvMapper HolMapper => _holmapper ?? (_holmapper = new HolidaysCsvMapper(Settings.Default.FilePath));
        static WorkPatternCsvMapper WorkPatternMapper = _workPatternMapper ?? (_workPatternMapper = new WorkPatternCsvMapper(Settings.Default.FilePath));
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

        private static int DeleteTimeLog(DeleteTimeLogOptions opts, MergeDiskRepository<TimeLogEntry> repository)
        {
            var spec = opts.GetSearchSpecification();
            var found = repository.FindAll().Where(t => spec.IsSatisfiedBy(t)).ToArray();

            // Confirm the deletion.
            WriteLine("Delete {0} time log entries?", found.Count());
            var confirm = AnsiConsole.Confirm("Are you sure?", false);
            if (!confirm)
            {
                WriteLine("Aborted.");
                return 0;
            }
            foreach (var t in found)
            {
                WriteLine("Deleting {0} ({1})", t.ID, t.StartTime);
                repository.Delete(t);
            }
            repository.SaveChanges();
            CheckPause(opts);
            return 0;
        }

        public static int DelHoliday(DeleteHolidayOptions delHolOpts, IMapper<Holiday> holmapper)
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

        public static int DelWorkPattern(DeleteWorkPatternOptions options, IMapper<DefaultWorkPattern> mapper)
        {
            var found = mapper.LoadAll().Where(w => options != null && w.ID.ToString().ToLower().StartsWith(options.ID.ToLower()));
            if (found.Count() == 1)
            {
                mapper.Delete(found.First());
            }
            CheckPause(options);
            return 0;
        }

        public static int SearchHolidays(SearchHolidayOptions schHolOpts, IMapper<Holiday> holmapper)
        {
            var results = holmapper.LoadAll().Where(h => schHolOpts != null && schHolOpts.SearchSpecification.IsSatisfiedBy(h));
            var t = new Table();
            t.AddColumns(
                new TableColumn("ID"),
                new TableColumn("Day"),
                new TableColumn("Date"),
                new TableColumn("Work Hours").RightAligned(),
                new TableColumn("WFH"),
                new TableColumn("Title")
            );
            foreach (var h in results.OrderBy(m => m.Date))
            {
                var wfhTag = h.WorkedFromHome ? "(WFH)" : "";
                t.Rows.Add(new List<IRenderable>
                {
                    new Markup(h.ID.ToString().Substring(0, 8)),
                    new Markup(h.Date.DayOfWeek.ToString().Substring(0, 3)),
                    new Markup($"{h.Date:yyyy-MM-dd}"),
                    new Markup($"{h.WorkHours:0.00}"),
                    new Markup(wfhTag),
                    new Markup(h.Title)
                });
            }
            AnsiConsole.Write(t);
            CheckPause(schHolOpts);
            return 0;
        }

        private static int SearchWorkPatterns(SearchWorkPatternsOptions opts, IMapper<DefaultWorkPattern> workPatternMapper)
        {
            if (opts == null) return 1;
            var results = workPatternMapper.LoadAll().Where(p => opts.Specification.IsSatisfiedBy(p));
            foreach (var p in results.OrderBy(v => v.StartDate))
            {
                WriteLine();
                Write($"{p.Name} ({p.ID.ToString().Substring(0, 8)})\tApplies from {p.StartDate:yyyy-MM-dd}");
                if (p.EndDate.HasValue) WriteLine($" to {p.EndDate:yyyy-MM-dd}");
                else WriteLine();

                var tab = new Table();
                tab.AddColumns(
                            new TableColumn(""),
                            new TableColumn("Sun").RightAligned(),
                            new TableColumn("Mon").RightAligned(),
                            new TableColumn("Tue").RightAligned(),
                            new TableColumn("Wed").RightAligned(),
                            new TableColumn("Thu").RightAligned(),
                            new TableColumn("Fri").RightAligned(),
                            new TableColumn("Sat").RightAligned(),
                            new TableColumn("Total").RightAligned()
                        );

                var hours = new List<IRenderable>() { new Markup("Expected") };
                var wfh = new List<IRenderable>() { new Markup("WFH") };
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    hours.Add(new Markup(TimeSpan.FromHours((double)p.DefaultHours[day]).FormatLongTime(_fraction)));
                    wfh.Add(new Markup(p.DefaultWfh[day] ? "WFH" : " "));
                }
                tab.Rows.Add(hours);
                tab.Rows.Add(wfh);

                AnsiConsole.Write(tab);
                WriteLine();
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
            var t = new Table();
            t.AddColumns(
                                new TableColumn("Week Ending"),
                                new TableColumn("Hours"),
                                new TableColumn("Overtime").RightAligned()
            );
            var flexTime = alltimes.GetFlexReport(startday, endDay);
            foreach (var wks in flexTime.FlexTimes.OrderBy(tm => tm.WeekEndDate))
            {
                t.Rows.Add(new List<IRenderable>
                {
                                new Markup(wks.WeekEndDate.ToString("dd/MM/yyyy")),
                                new Markup(wks.WorkedHours.FormatLongTime(_fraction)),
                                new Markup(wks.FlexTime.FormatLongTime(_fraction))
                });
            }
            // The Big Show - total for all weeks.
            t.AddEmptyRow();
            t.Rows.Add(new List<IRenderable>() { new Markup("Total"), new Markup(string.Empty), new Markup(flexTime.TotalFlexTime.FormatLongTime(_fraction)) });

            AnsiConsole.Write(t);
            WriteLine();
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
            var tab = new Table();
            tab.AddColumns(
                            new TableColumn("Project"),
                            new TableColumn("Sun").RightAligned(),
                            new TableColumn("Mon").RightAligned(),
                            new TableColumn("Tue").RightAligned(),
                            new TableColumn("Wed").RightAligned(),
                            new TableColumn("Thu").RightAligned(),
                            new TableColumn("Fri").RightAligned(),
                            new TableColumn("Sat").RightAligned(),
                            new TableColumn("Total").RightAligned()
            );

            // Start times.
            if (weeklyOptions.ShowStartAndEnd)
            {
                var startrow = new List<IRenderable>();
                startrow.Add(new Markup("Start"));

                var endrow = new List<IRenderable>();
                endrow.Add(new Markup("End"));

                var breakrow = new List<IRenderable>();
                breakrow.Add(new Markup("Breaks"));
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    startrow.Add(new Markup(string.Format("{0:HH:mm}", alltimes.GetStartTime(day))));
                    endrow.Add(new Markup(string.Format("{0:HH:mm}", alltimes.GetEndTime(day))));
                    breakrow.Add(new Markup(alltimes.GetBreakTotal(day).FormatLongTime(_fraction)));
                }
                tab.Rows.Add(startrow);
                tab.Rows.Add(endrow);
                tab.Rows.Add(breakrow);
                tab.AddEmptyRow();
            }
            foreach (var project in alltimes.Projects)
            {
                var row = new List<IRenderable>();
                if (alltimes.GetTotal(project).Ticks > 0)
                {
                    row.Add(new Markup(project));
                    foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                    {
                        var entry = alltimes.GetTime(day, project);
                        row.Add(new Markup(entry.FormatLongTime(_fraction)));
                    }
                    var projtotal = alltimes.GetTotal(project);
                    row.Add(new Markup(projtotal.FormatLongTime(_fraction)));
                    tab.Rows.Add(row);
                }
            }
            tab.AddEmptyRow();
            var totalrow = new List<IRenderable>();
            totalrow.Add(new Markup("Total"));
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                var total = alltimes.GetTotal(day);
                totalrow.Add(new Markup(total.FormatLongTime(_fraction)));
            }
            var weektotal = alltimes.GetTotal();
            totalrow.Add(new Markup(weektotal.FormatLongTime(_fraction)));
            tab.Rows.Add(totalrow);

            var remain = alltimes.GetRemainingTime();
            var remainrow = new List<IRenderable>();
            remainrow.Add(new Markup("Remaining"));
            var expectedRow = new List<IRenderable>();
            expectedRow.Add(new Markup("Expected"));
            var wfhRow = new List<IRenderable>() { new Markup("WFH") };
            var holidayRow = new List<IRenderable>() { new Markup("") };
            var nonWfhHolidays = false;
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                if (IsWeekend(day))
                {
                    remainrow.Add(new Markup("-"));
                    expectedRow.Add(new Markup("-"));
                    wfhRow.Add(new Markup(" "));
                    holidayRow.Add(new Markup(""));
                }
                else
                {
                    remainrow.Add(new Markup(alltimes.GetRemainingTime(day).FormatLongTime(_fraction)));
                    expectedRow.Add(new Markup(alltimes.GetExpectedHours(day).FormatLongTime(_fraction)));
                    wfhRow.Add(new Markup(xpec.GetExpectedWfh(targetday, day) ? "WFH" : " "));
                    var holTitle = xpec.GetHoliday(targetday, day)?.Title ?? "";
                    holidayRow.Add(new Markup(holTitle == "WFH" ? "" : holTitle));
                    nonWfhHolidays |= holTitle != "" && holTitle != "WFH";
                }
            }
            expectedRow.Add(new Markup(alltimes.GetExpectedHours(sunday, saturday).FormatLongTime(_fraction)));
            tab.Rows.Add(expectedRow);
            remainrow.Add(new Markup(remain.FormatLongTime(_fraction)));
            tab.Rows.Add(remainrow);
            tab.Rows.Add(wfhRow);
            if (nonWfhHolidays)
            {
                tab.AddEmptyRow();
                tab.Rows.Add(holidayRow);
            }

            AnsiConsole.Write(tab);
            WriteLine();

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
                tab.AddColumn("Project");

                // Header row.
                foreach (var v in (from i in monthData select i.Week).Distinct().OrderBy(i => i))
                {
                    tab.AddColumn(new TableColumn(v.ToString()).RightAligned());
                }
                tab.AddColumn(new TableColumn("Total").RightAligned());

                // Table data.
                foreach (var i in monthData.Select(v => v.Project).OrderBy(v => v).Distinct())
                {
                    var projRow = new List<IRenderable>();
                    projRow.Add(new Markup(i));
                    foreach (var v in monthData.Select(k => k.Week).Distinct())
                    {
                        var d = monthData.Where(k => k.Project == i && k.Week == v).Select(k => k.Duration);
                        projRow.Add(new Markup(new TimeSpan(d.Sum()).FormatLongTime(_fraction)));
                    }
                    projRow.Add(new Markup(new TimeSpan(monthData.Where(k => k.Project == i).Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                    tab.Rows.Add(projRow);
                }

                // Total row.
                tab.AddEmptyRow();
                var totalrow = new List<IRenderable>();
                totalrow.Add(new Markup("Total"));
                foreach (var v in (from i in monthData select i.Week).Distinct().OrderBy(i => i))
                {
                    totalrow.Add(new Markup(new TimeSpan(monthData.Where(k => k.Week == v).Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                }
                totalrow.Add(new Markup(new TimeSpan(monthData.Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                tab.Rows.Add(totalrow);
                AnsiConsole.Write(tab);
                WriteLine();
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
            sv.Run(so.Verbose);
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
                var tab = new Table();
                tab.AddColumn("Project");
                // Header row.
                foreach (var v in (from i in yeardata select i.Quarter).Distinct().OrderBy(i => i))
                {
                    tab.AddColumn(new TableColumn(string.Format("Q{0}", v)).RightAligned());
                }
                tab.AddColumn(new TableColumn("Total").RightAligned());

                // Table data.
                foreach (var i in yeardata.Select(v => v.Project).OrderBy(v => v).Distinct())
                {
                    var row = new List<IRenderable>();
                    row.Add(new Markup(i));
                    foreach (var v in yeardata.Select(k => k.Quarter).Distinct())
                    {
                        var d = yeardata.Where(k => k.Project == i && k.Quarter == v).Select(k => k.Duration);
                        row.Add(new Markup(new TimeSpan(d.Sum()).FormatLongTime(_fraction)));
                    }
                    row.Add(new Markup(new TimeSpan(yeardata.Where(k => k.Project == i).Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                    tab.Rows.Add(row);
                }

                // Total row.
                tab.AddEmptyRow();
                var totalrow = new List<IRenderable>();
                totalrow.Add(new Markup("Total"));
                foreach (var v in (from i in yeardata select i.Quarter).Distinct().OrderBy(i => i))
                {
                    totalrow.Add(new Markup(new TimeSpan(yeardata.Where(k => k.Quarter == v).Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                }
                totalrow.Add(new Markup(new TimeSpan(yeardata.Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                tab.Rows.Add(totalrow);
                AnsiConsole.Write(tab);
                WriteLine();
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
            IDataImporter importer = argsubs.SourceType.ToLower() switch
            {
                "clockify" => new ClockifyCsvImporter(argsubs.FileName),
                "tk07" => new TkCsvImporter(argsubs.FileName),
                _ => throw new ArgumentException($"Unknown source type: {argsubs.SourceType}")
            };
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
