using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Reflection;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.DataSources.Text;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
using AssimilationSoftware.TimeKeeper.CLI.Options;
using AssimilationSoftware.TimeKeeper.CLI.Properties;
using AssimilationSoftware.TimeKeeper.CLI.Views;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Reports;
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
        static HolidaysCsvMapper? _holMapper;
        static OriginShardRepository<Holiday>? _holRepo;
        static WorkPatternCsvMapper? _workPatternMapper;
        static ExpectedHoursService? _xhs;
        static OriginShardRepository<TimeLogEntry>? _repository;

        static void Main(string[] args)
        {
            if (!Settings.Default.Configured)
            {
                Parser.Default.ParseArguments<ConfigureSubOptions>(args)
                    .MapResult(Initialise, errs => 1);
            }

            // Process commands. Configuration is lazy-loaded as needed.
            var types = Assembly.GetExecutingAssembly().GetTypes().Where(t => t.GetCustomAttribute<VerbAttribute>() != null).ToArray();
            Parser.Default.ParseArguments(args, types)
                .WithParsed<ConfigureSubOptions>(opts => Initialise(opts))
                .WithParsed<AddHolidayOptions>(opts => AddHoliday(opts, Xhs))
                .WithParsed<SetWfhOptions>(opts => SetWfh(opts, Xhs))
                .WithParsed<DeleteHolidayOptions>(opts => DelHoliday(opts, HolidayRepository))
                .WithParsed<SearchHolidayOptions>(opts => SearchHolidays(opts, HolidayRepository))
                .WithParsed<FlexOptions>(opts => ShowFlexTime(opts, Xhs, Repository))
                .WithParsed<WeeklySubOptions>(opts => WeeklyReport(opts, Xhs, Repository))
                .WithParsed<MonthlySubOptions>(opts => MonthlyReport(opts, Xhs, Repository))
                .WithParsed<QuarterlyOptions>(opts => QuarterlyReport(opts, Xhs, Repository))
                .WithParsed<SearchOptions>(opts => Search(opts, Xhs, Repository))
                .WithParsed<DeleteTimeLogOptions>(opts => DeleteTimeLog(opts, Repository))
                .WithParsed<YearlySubOptions>(opts => YearlyReport(opts, Xhs, Repository))
                .WithParsed<CommitOptions>(opts => CommitChanges(opts, Repository))
                .WithParsed<ImportOptions>(opts => Import(opts, Repository))
                .WithParsed<AddWorkPatternOptions>(opts => AddWorkPattern(opts, Xhs))
                .WithParsed<DeleteWorkPatternOptions>(opts => DelWorkPattern(opts, WorkPatternRepository))
                .WithParsed<SearchWorkPatternsOptions>(opts => SearchWorkPatterns(opts, WorkPatternRepository))
                .WithParsed<UpdateWorkPatternOptions>(opts => UpdateWorkPattern(opts, Xhs))
                .WithNotParsed(errs => HandleErrors(errs));
        }

        private static void CheckForCommit(OriginShardRepository<TimeLogEntry> repository)
        {
            repository.FindAll();
            var uncommitted = repository.FindObsoleteRevisionIds().Count();
            if (uncommitted > 64)
            {
                WriteLine("There are uncommitted changes. It's recommended to commit them now.");
                var confirm = AnsiConsole.Confirm("Commit changes now?", false);
                if (confirm)
                {
                    var committedCount = repository.Compress();
                    WriteLine($"{committedCount} change(s) committed.");
                }
            }
            else
            {
                WriteLine($"There are {uncommitted} uncommitted change(s).");
            }
        }

        private static int HandleErrors(object errs)
        {
            return 1;
        }

        private static IEnumerable<HolidaysCsvMapper> GetHolidayMappers()
        {
            foreach (var f in Directory.GetFiles(Environment.ExpandEnvironmentVariables(Settings.Default.FilePath), "holidays-*.csv"))
            {
                yield return new HolidaysCsvMapper(f);
            }
        }

        private static IEnumerable<WorkPatternCsvMapper> GetWorkPatternMappers()
        {
            foreach (var f in Directory.GetFiles(Environment.ExpandEnvironmentVariables(Settings.Default.FilePath), "workPatterns-*.csv"))
            {
                yield return new WorkPatternCsvMapper(f);
            }
        }

        private static IEnumerable<TimeLogCsvSource> GetTimeLogSources()
        {
            foreach (var f in Directory.GetFiles(Environment.ExpandEnvironmentVariables(Settings.Default.FilePath), "time-*.csv"))
            {
                yield return new TimeLogCsvSource(f);
            }
        }

        static HolidaysCsvMapper HolMapper => _holMapper ?? (_holMapper = new HolidaysCsvMapper(Settings.Default.FilePath, $"holidays-{Environment.MachineName}.csv"));
        static OriginShardRepository<Holiday> HolidayRepository = _holRepo ?? (_holRepo = new OriginShardRepository<Holiday>(HolMapper, GetHolidayMappers().ToArray()));
        static WorkPatternCsvMapper WorkPatternMapper = _workPatternMapper ?? (_workPatternMapper = new WorkPatternCsvMapper(Settings.Default.FilePath, $"workPatterns-{Environment.MachineName}.csv"));
        static OriginShardRepository<DefaultWorkPattern> WorkPatternRepository = new OriginShardRepository<DefaultWorkPattern>(WorkPatternMapper, GetWorkPatternMappers().ToArray());
        static ExpectedHoursService Xhs => _xhs ?? (_xhs = new ExpectedHoursService(HolidayRepository, WorkPatternRepository));
        static OriginShardRepository<TimeLogEntry> Repository => _repository ?? (_repository = new OriginShardRepository<TimeLogEntry>(new TimeLogCsvSource(Path.Combine(Settings.Default.FilePath, $"time-{Environment.MachineName}.csv")), GetTimeLogSources().ToArray()));

        public static int AddHoliday(AddHolidayOptions addHolOpts, ExpectedHoursService xhs)
        {
            // Write a new holiday record (or records) to the holidays list.
            {
                for (var d = addHolOpts.StartDay.Date; d <= (addHolOpts.EndDay ?? addHolOpts.StartDay); d = d.AddDays(1))
                {
                    if (addHolOpts.OverwriteExisting || xhs.GetExpectedHours(d) != addHolOpts.WorkHours)
                    {
                        xhs.SetExpectedHoursOverride(addHolOpts.Name, d, addHolOpts.WorkHours, addHolOpts.WorkedFromHome);
                    }
                }
            }
            CheckPause(addHolOpts);
            return 0;
        }

        public static int AddWorkPattern(AddWorkPatternOptions options, ExpectedHoursService xhs)
        {
            xhs.AddWorkPattern(options.StartDay, options.EndDay, options.Name,
                options.WorkHours.Split(',').Select(h => decimal.Parse(h)).ToArray(),
                options.WorkFromHome.Split(',').Select(w => bool.Parse(w)).ToArray());
            CheckPause(options);
            return 0;
        }

        public static int SetWfh(SetWfhOptions addWfhOpts, ExpectedHoursService xhs)
        {
            for (var d = addWfhOpts.StartDay.Date;
                d <= (addWfhOpts.EndDay ?? addWfhOpts.StartDay);
                d = d.AddDays(1))
            {
                xhs.SetWfh(d, !addWfhOpts.RemoveWfhFlag);
            }
            CheckPause(addWfhOpts);
            return 0;
        }

        private static int DeleteTimeLog(DeleteTimeLogOptions opts, OriginShardRepository<TimeLogEntry> repository)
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

        public static int DelHoliday(DeleteHolidayOptions delHolOpts, IRepository<Holiday> holMapper)
        {
            // Remove the holiday with the given ID.
            var found = holMapper.FindAll().Where(h => delHolOpts != null && h.ID.ToString().ToLower().StartsWith(delHolOpts.ID.ToLower())).ToArray();
            // Only perform the deletion if it's a unique match.
            if (found.Count() == 1)
            {
                holMapper.Delete(found.First());
            }
            CheckPause(delHolOpts);
            return 0;
        }

        public static int DelWorkPattern(DeleteWorkPatternOptions options, IRepository<DefaultWorkPattern> mapper)
        {
            var found = mapper.FindAll().Where(w => options != null && w.ID.ToString().ToLower().StartsWith(options.ID.ToLower()));
            if (found.Count() == 1)
            {
                mapper.Delete(found.First());
            }
            CheckPause(options);
            return 0;
        }

        public static int SearchHolidays(SearchHolidayOptions schHolOpts, OriginShardRepository<Holiday> holMapper)
        {
            var results = holMapper.FindAll().Where(h => schHolOpts != null && schHolOpts.SearchSpecification.IsSatisfiedBy(h));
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

        private static int SearchWorkPatterns(SearchWorkPatternsOptions opts, OriginShardRepository<DefaultWorkPattern> workPatternMapper)
        {
            if (opts == null) return 1;
            var results = workPatternMapper.FindAll().Where(p => opts.Specification.IsSatisfiedBy(p));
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

        public static int ShowFlexTime(FlexOptions flexOptions, ExpectedHoursService xhs, OriginShardRepository<TimeLogEntry> repository)
        {
            // Don't count this week. The end of last week is "one".
            var endDay = DateTime.Today.GoBackTo(DayOfWeek.Sunday);
            var startDay = flexOptions.StartDate ?? endDay.AddDays(-7 * flexOptions.Weeks);
            var allTimes = new ViewModel(repository, xhs);
            allTimes.Refresh();
            var t = new Table();
            t.AddColumns(
                                new TableColumn("Week Ending"),
                                new TableColumn("Hours"),
                                new TableColumn("Overtime").RightAligned()
            );
            var flexTime = allTimes.GetFlexReport(startDay, endDay);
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

        public static int WeeklyReport(WeeklySubOptions weeklyOptions, ExpectedHoursService xhs, OriginShardRepository<TimeLogEntry> repository)
        {
            var targetDay = DateTime.Today;
            // Read an argument from the command line and go back that number of weeks.
            try
            {
                targetDay = targetDay.AddDays(-7 * weeklyOptions.WeeksAgo);
            }
            catch (Exception)
            {
                WriteLine("Parse error: can't go back {0} weeks.", weeklyOptions.WeeksAgo);
            }
            _fraction = weeklyOptions.Decimal;

            var allTimes = new ViewModel(repository, xhs);

            // Add (optional) lunch duration.

            allTimes.LoadTime();
            DateTime? endToday = null;

            if (weeklyOptions.EndAt != 0)
            {
                var changeTime = weeklyOptions.EndAt;
                int minutes;
                var hours = Math.DivRem(changeTime, 100, out minutes);
                endToday = DateTime.Today.AddHours(hours).AddMinutes(minutes);
            }

            var sunday = targetDay.GoBackTo(DayOfWeek.Sunday);
            var saturday = targetDay.GoForthTo(DayOfWeek.Saturday);
            // Print the results.
            if (targetDay != DateTime.Today)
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
                var startRow = new List<IRenderable>
                {
                    new Markup("Start")
                };

                var endRow = new List<IRenderable>
                {
                    new Markup("End")
                };

                var breakRow = new List<IRenderable>
                {
                    new Markup("Breaks")
                };
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    startRow.Add(new Markup(string.Format("{0:HH:mm}", allTimes.GetStartTime(sunday.GoForthTo(day)))));
                    endRow.Add(new Markup(string.Format("{0:HH:mm}", allTimes.GetEndTime(sunday.GoForthTo(day)))));
                    breakRow.Add(new Markup(allTimes.GetBreakTotal(sunday.GoForthTo(day)).FormatLongTime(_fraction)));
                }
                tab.Rows.Add(startRow);
                tab.Rows.Add(endRow);
                tab.Rows.Add(breakRow);
                tab.AddEmptyRow();
            }
            foreach (var project in allTimes.GetProjects(sunday, saturday))
            {
                var row = new List<IRenderable>();
                if (allTimes.GetTotal(project, sunday, saturday).Ticks > 0)
                {
                    row.Add(new Markup(project.EscapeMarkup()));
                    foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                    {
                        var entry = allTimes.GetTime(sunday.GoForthTo(day), project);
                        row.Add(new Markup(entry.FormatLongTime(_fraction)));
                    }
                    var projTotal = allTimes.GetTotal(project, sunday, saturday);
                    row.Add(new Markup(projTotal.FormatLongTime(_fraction)));
                    tab.Rows.Add(row);
                }
            }
            tab.AddEmptyRow();
            var totalRow = new List<IRenderable>
            {
                new Markup("Total")
            };
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                var total = allTimes.GetTotal(sunday.GoForthTo(day));
                totalRow.Add(new Markup(total.FormatLongTime(_fraction)));
            }
            var weekTotal = allTimes.GetTotal(sunday, saturday);
            totalRow.Add(new Markup(weekTotal.FormatLongTime(_fraction)));
            tab.Rows.Add(totalRow);

            var remain = allTimes.GetRemainingWeeklyTime(targetDay);
            var remainRow = new List<IRenderable>
            {
                new Markup("Remaining")
            };
            var expectedRow = new List<IRenderable>
            {
                new Markup("Expected")
            };
            var wfhRow = new List<IRenderable>() { new Markup("WFH") };
            var holidayRow = new List<IRenderable>() { new Markup("") };
            var nonWfhHolidays = false;
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                if (IsWeekend(day))
                {
                    remainRow.Add(new Markup("-"));
                    expectedRow.Add(new Markup("-"));
                    wfhRow.Add(new Markup(" "));
                    holidayRow.Add(new Markup(""));
                }
                else
                {
                    remainRow.Add(new Markup(allTimes.GetRemainingTime(sunday.GoForthTo(day)).FormatLongTime(_fraction)));
                    expectedRow.Add(new Markup(allTimes.GetExpectedHours(sunday.GoForthTo(day)).FormatLongTime(_fraction)));
                    wfhRow.Add(new Markup(xhs.GetExpectedWfh(sunday.GoForthTo(day)) ? "WFH" : " "));
                    var holTitle = xhs.GetHolidays(sunday.GoForthTo(day)).FirstOrDefault()?.Title ?? "";
                    holidayRow.Add(new Markup(holTitle == "WFH" ? "" : holTitle));
                    nonWfhHolidays |= holTitle != "" && holTitle != "WFH";
                }
            }
            expectedRow.Add(new Markup(allTimes.GetExpectedHours(sunday, saturday).FormatLongTime(_fraction)));
            tab.Rows.Add(expectedRow);
            remainRow.Add(new Markup(remain.FormatLongTime(_fraction)));
            tab.Rows.Add(remainRow);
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
                if (allTimes.GetRemainingTime(DateTime.Today).Ticks > 0 && allTimes.GetEndTime(DateTime.Today).HasValue)
                {
                    // Last time + time remaining + flex time debt (if applicable).
                    WriteLine("\nToday can finish at: {0:h:mm tt}", endToday ?? allTimes.GetProjectedEndTime(DateTime.Today));
                }
            }
            CheckPause(weeklyOptions);
            return 0;
        }

        public static int MonthlyReport(MonthlySubOptions monthlyOptions, ExpectedHoursService xhs, OriginShardRepository<TimeLogEntry> repository)
        {
            var allTimes = new ViewModel(repository, xhs);
            allTimes.Refresh();
            var report = PeriodReport.Create(
                allTimes.Find(_ => true),
                new MonthlyPeriodSelection(monthlyOptions.Year, monthlyOptions.Month));

            if (report.Projects.Count > 0)
            {
                var tab = new Table();
                tab.AddColumn("Project");

                // Header row.
                foreach (var label in report.PeriodLabels)
                {
                    tab.AddColumn(new TableColumn(label.ToString()).RightAligned());
                }
                tab.AddColumn(new TableColumn("Total").RightAligned());

                // Table data.
                foreach (var project in report.Projects)
                {
                    var projRow = new List<IRenderable>
                    {
                        new Markup(project.Project.EscapeMarkup())
                    };
                    foreach (var bucketTotal in project.BucketTotals)
                    {
                        projRow.Add(new Markup(bucketTotal.FormatLongTime(_fraction)));
                    }
                    projRow.Add(new Markup(project.Total.FormatLongTime(_fraction)));
                    tab.Rows.Add(projRow);
                }

                // Total row.
                tab.AddEmptyRow();
                var totalRow = new List<IRenderable>
                {
                    new Markup("Total")
                };
                foreach (var bucketTotal in report.BucketTotals)
                {
                    totalRow.Add(new Markup(bucketTotal.FormatLongTime(_fraction)));
                }
                totalRow.Add(new Markup(report.Total.FormatLongTime(_fraction)));
                tab.Rows.Add(totalRow);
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

        public static int QuarterlyReport(QuarterlyOptions qo, ExpectedHoursService xhs, OriginShardRepository<TimeLogEntry> repository)
        {
            var allTimes = new ViewModel(repository, xhs);
            allTimes.Refresh();
            var report = PeriodReport.Create(
                allTimes.Find(_ => true),
                new QuarterlyPeriodSelection(qo.Year == 0 ? DateTime.Now.Year : qo.Year,
                    qo.Quarter == 0 ? (DateTime.Now.Month - 1) / 3 + 1 : qo.Quarter));

            if (report.Projects.Count > 0)
            {
                var tab = new Table();
                tab.AddColumn("Project");

                foreach (var label in report.PeriodLabels)
                {
                    tab.AddColumn(new TableColumn(new DateTime(DateTime.Now.Year, label, 1).ToString("MMM")).RightAligned());
                }
                tab.AddColumn(new TableColumn("Total").RightAligned());

                foreach (var project in report.Projects)
                {
                    var projRow = new List<IRenderable>
                    {
                        new Markup(project.Project.EscapeMarkup())
                    };
                    foreach (var bucketTotal in project.BucketTotals)
                    {
                        projRow.Add(new Markup(bucketTotal.FormatLongTime(_fraction)));
                    }
                    projRow.Add(new Markup(project.Total.FormatLongTime(_fraction)));
                    tab.Rows.Add(projRow);
                }

                tab.AddEmptyRow();
                var totalRow = new List<IRenderable>
                {
                    new Markup("Total")
                };
                foreach (var bucketTotal in report.BucketTotals)
                {
                    totalRow.Add(new Markup(bucketTotal.FormatLongTime(_fraction)));
                }
                totalRow.Add(new Markup(report.Total.FormatLongTime(_fraction)));
                tab.Rows.Add(totalRow);
                AnsiConsole.Write(tab);
                WriteLine();
            }
            else
            {
                WriteLine("No data to summarise.");
            }

            CheckPause(qo);
            return 0;
        }

        public static int Search(SearchOptions so, ExpectedHoursService xhs, OriginShardRepository<TimeLogEntry> repository)
        {
            var vm = new ViewModel(repository, xhs);
            var sv = new SearchView
            {
                Search = so.GetSearchSpecification(xhs),
                Model = vm
            };
            sv.Run(so.Verbose);
            CheckPause(so);
            return 0;
        }

        public static int YearlyReport(YearlySubOptions yearlyOptions, ExpectedHoursService xhs, OriginShardRepository<TimeLogEntry> repository)
        {
            var allTimes = new ViewModel(repository, xhs);
            allTimes.Refresh();
            var searchStartDate = new DateTime(yearlyOptions.Year, 1, 1);
            var searchEndDate = new DateTime(yearlyOptions.Year, 12, 31);

            // TODO: Summarise year by client or project, depending on an option.
            var yearData = allTimes.SearchByDateRange(searchStartDate, searchEndDate)
                .GroupBy(c => new { c.Project, Quarter = ((c.StartTime.Month - 1) / 3) + 1 })
                .Select(g => new { g.Key.Project, g.Key.Quarter, Duration = g.Sum(a => a.Duration().Ticks) })
                .ToArray();

            if (yearData.Count() > 0)
            {
                var tab = new Table();
                tab.AddColumn("Project");
                // Header row.
                foreach (var v in (from i in yearData select i.Quarter).Distinct().OrderBy(i => i))
                {
                    tab.AddColumn(new TableColumn(string.Format("Q{0}", v)).RightAligned());
                }
                tab.AddColumn(new TableColumn("Total").RightAligned());

                // Table data.
                foreach (var i in yearData.Select(v => v.Project).OrderBy(v => v).Distinct())
                {
                    var row = new List<IRenderable>
                    {
                        new Markup(i.EscapeMarkup())
                    };
                    foreach (var v in yearData.Select(k => k.Quarter).Distinct())
                    {
                        var d = yearData.Where(k => k.Project == i && k.Quarter == v).Select(k => k.Duration);
                        row.Add(new Markup(new TimeSpan(d.Sum()).FormatLongTime(_fraction)));
                    }
                    row.Add(new Markup(new TimeSpan(yearData.Where(k => k.Project == i).Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                    tab.Rows.Add(row);
                }

                // Total row.
                tab.AddEmptyRow();
                var totalRow = new List<IRenderable>
                {
                    new Markup("Total")
                };
                foreach (var v in (from i in yearData select i.Quarter).Distinct().OrderBy(i => i))
                {
                    totalRow.Add(new Markup(new TimeSpan(yearData.Where(k => k.Quarter == v).Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                }
                totalRow.Add(new Markup(new TimeSpan(yearData.Select(k => k.Duration).Sum()).FormatLongTime(_fraction)));
                tab.Rows.Add(totalRow);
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

        public static int CommitChanges(CommitOptions argSubs, OriginShardRepository<TimeLogEntry> repository)
        {
            // TODO: Check for conflicts.
            repository.FindAll();
            var committedCount = repository.Compress();
            WriteLine($"{committedCount} change(s) committed.");
            CheckPause(argSubs);
            return 0;
        }

        public static int Import(ImportOptions argSubs, OriginShardRepository<TimeLogEntry> repository)
        {
            IDataImporter importer = argSubs.SourceType.ToLower() switch
            {
                "clockify" => new ClockifyCsvImporter(argSubs.FileName),
                "tk07" => new TkCsvImporter(argSubs.FileName),
                "clockify-txt" => new ClockifyTxtImporter(argSubs.FileName),
                _ => throw new ArgumentException($"Unknown source type: {argSubs.SourceType}")
            };
            Console.WriteLine($"Importing from {argSubs.FileName} as {argSubs.SourceType} format...");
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

            CheckForCommit(Repository);
            CheckPause(argSubs);
            return 0;
        }

        private static void CheckPause(GeneralOptions argSubs)
        {
            if (argSubs.PauseAtEnd)
            {
                WriteLine("Press a key to exit.");
                Console.ReadKey();
            }
        }

        private static int Initialise(ConfigureSubOptions configOptions)
        {
            if (!string.IsNullOrEmpty(configOptions.DataFilePath))
            {
                Settings.Default.FilePath = configOptions.DataFilePath;
            }
            if (!string.IsNullOrEmpty(configOptions.DefaultImportType))
            {
                Settings.Default.DefaultImportType = configOptions.DefaultImportType;
            }
            WriteLine();
            if (configOptions.IsConfigSupplied)
            {
                Settings.Default.Configured = true;
                Settings.Default.Save();
            }
            
            if (configOptions.Verbose)
            {
                Console.WriteLine($"Data file path set to: {Settings.Default.FilePath}");
                Console.WriteLine($"Default import type set to: {Settings.Default.DefaultImportType}");
            }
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
