using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Reports
{
    public sealed class MonthlyPeriodSelection
    {
        public MonthlyPeriodSelection(int year, int month)
        {
            _ = new DateTime(year, month, 1);
            Year = year;
            Month = month;
        }

        public int Year { get; }
        public int Month { get; }
    }

    public sealed class QuarterlyPeriodSelection
    {
        public QuarterlyPeriodSelection(int year, int quarter)
        {
            if (quarter < 1 || quarter > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(quarter), "Quarter must be between 1 and 4.");
            }

            _ = new DateTime(year, (quarter - 1) * 3 + 1, 1);
            Year = year;
            Quarter = quarter;
        }

        public int Year { get; }
        public int Quarter { get; }
    }

    public sealed class YearlyPeriodSelection
    {
        public YearlyPeriodSelection(int year)
        {
            _ = new DateTime(year, 1, 1);
            Year = year;
        }

        public int Year { get; }
    }

    public sealed class PeriodReport
    {
        private PeriodReport(
            IReadOnlyList<int> periodLabels,
            IReadOnlyList<ProjectPeriodTotal> projects,
            IReadOnlyList<TimeSpan> bucketTotals,
            TimeSpan total)
        {
            PeriodLabels = periodLabels;
            Projects = projects;
            BucketTotals = bucketTotals;
            Total = total;
        }

        public IReadOnlyList<int> PeriodLabels { get; }
        public IReadOnlyList<ProjectPeriodTotal> Projects { get; }
        public IReadOnlyList<TimeSpan> BucketTotals { get; }
        public TimeSpan Total { get; }

        public static PeriodReport Create(IEnumerable<TimeLogEntry> entries, MonthlyPeriodSelection period)
        {
            ArgumentNullException.ThrowIfNull(entries);
            ArgumentNullException.ThrowIfNull(period);

            var searchStartDate = new DateTime(period.Year, period.Month, 1);
            while (searchStartDate.WeekNumber() == searchStartDate.AddDays(-1).WeekNumber())
            {
                searchStartDate = searchStartDate.AddDays(-1);
            }

            var searchEndDate = new DateTime(period.Year, period.Month, DateTime.DaysInMonth(period.Year, period.Month));
            while (searchEndDate.WeekNumber() == searchEndDate.AddDays(1).WeekNumber())
            {
                searchEndDate = searchEndDate.AddDays(1);
            }

            var selectedEntries = entries
                .Where(entry => entry.StartTime >= searchStartDate && entry.EndTime <= searchEndDate)
                .ToArray();
            var periodLabels = selectedEntries
                .Select(entry => entry.StartTime.WeekNumber())
                .Distinct()
                .OrderBy(week => week)
                .ToArray();
            var projectNames = selectedEntries
                .Select(entry => entry.Project)
                .Distinct()
                .OrderBy(project => project)
                .ToArray();

            var projects = projectNames
                .Select(project =>
                {
                    var bucketTotals = periodLabels
                        .Select(label => selectedEntries
                            .Where(entry => entry.Project == project && entry.StartTime.WeekNumber() == label)
                            .Select(entry => entry.EndTime - entry.StartTime)
                            .Aggregate(TimeSpan.Zero, (total, duration) => total + duration))
                        .ToArray();

                    return new ProjectPeriodTotal(
                        project,
                        Array.AsReadOnly(bucketTotals),
                        bucketTotals.Aggregate(TimeSpan.Zero, (total, duration) => total + duration));
                })
                .ToArray();

            var totalsByBucket = periodLabels
                .Select(label => selectedEntries
                    .Where(entry => entry.StartTime.WeekNumber() == label)
                    .Select(entry => entry.EndTime - entry.StartTime)
                    .Aggregate(TimeSpan.Zero, (total, duration) => total + duration))
                .ToArray();

            return new PeriodReport(
                Array.AsReadOnly(periodLabels),
                Array.AsReadOnly(projects),
                Array.AsReadOnly(totalsByBucket),
                totalsByBucket.Aggregate(TimeSpan.Zero, (total, duration) => total + duration));
        }

        public static PeriodReport Create(IEnumerable<TimeLogEntry> entries, QuarterlyPeriodSelection period)
        {
            ArgumentNullException.ThrowIfNull(entries);
            ArgumentNullException.ThrowIfNull(period);

            var searchStartDate = new DateTime(period.Year, (period.Quarter - 1) * 3 + 1, 1);
            var searchEndDate = searchStartDate.AddMonths(3).AddDays(-1);

            var selectedEntries = entries
                .Where(entry => entry.StartTime >= searchStartDate && entry.EndTime <= searchEndDate)
                .ToArray();
            var periodLabels = selectedEntries
                .Select(entry => entry.StartTime.Month)
                .Distinct()
                .OrderBy(month => month)
                .ToArray();
            var projectNames = selectedEntries
                .Select(entry => entry.Project)
                .Distinct()
                .OrderBy(project => project)
                .ToArray();

            var projects = projectNames
                .Select(project =>
                {
                    var bucketTotals = periodLabels
                        .Select(label => selectedEntries
                            .Where(entry => entry.Project == project && entry.StartTime.Month == label)
                            .Select(entry => entry.EndTime - entry.StartTime)
                            .Aggregate(TimeSpan.Zero, (total, duration) => total + duration))
                        .ToArray();

                    return new ProjectPeriodTotal(
                        project,
                        Array.AsReadOnly(bucketTotals),
                        bucketTotals.Aggregate(TimeSpan.Zero, (total, duration) => total + duration));
                })
                .ToArray();

            var totalsByBucket = periodLabels
                .Select(label => selectedEntries
                    .Where(entry => entry.StartTime.Month == label)
                    .Select(entry => entry.EndTime - entry.StartTime)
                    .Aggregate(TimeSpan.Zero, (total, duration) => total + duration))
                .ToArray();

            return new PeriodReport(
                Array.AsReadOnly(periodLabels),
                Array.AsReadOnly(projects),
                Array.AsReadOnly(totalsByBucket),
                totalsByBucket.Aggregate(TimeSpan.Zero, (total, duration) => total + duration));
        }

        public static PeriodReport Create(IEnumerable<TimeLogEntry> entries, YearlyPeriodSelection period)
        {
            ArgumentNullException.ThrowIfNull(entries);
            ArgumentNullException.ThrowIfNull(period);

            var searchStartDate = new DateTime(period.Year, 1, 1);
            var searchEndDate = new DateTime(period.Year, 12, 31);

            var selectedEntries = entries
                .Where(entry => entry.StartTime >= searchStartDate && entry.EndTime <= searchEndDate)
                .ToArray();
            if (selectedEntries.Length == 0)
            {
                return new PeriodReport(
                    Array.Empty<int>(),
                    Array.Empty<ProjectPeriodTotal>(),
                    Array.Empty<TimeSpan>(),
                    TimeSpan.Zero);
            }

            var periodLabels = Enumerable.Range(1, 4).ToArray();
            var projectNames = selectedEntries
                .Select(entry => entry.Project)
                .Distinct()
                .OrderBy(project => project)
                .ToArray();

            var projects = projectNames
                .Select(project =>
                {
                    var bucketTotals = periodLabels
                        .Select(label => selectedEntries
                            .Where(entry => entry.Project == project && ((entry.StartTime.Month - 1) / 3) + 1 == label)
                            .Select(entry => entry.EndTime - entry.StartTime)
                            .Aggregate(TimeSpan.Zero, (total, duration) => total + duration))
                        .ToArray();

                    return new ProjectPeriodTotal(
                        project,
                        Array.AsReadOnly(bucketTotals),
                        bucketTotals.Aggregate(TimeSpan.Zero, (total, duration) => total + duration));
                })
                .ToArray();

            var totalsByBucket = periodLabels
                .Select(label => selectedEntries
                    .Where(entry => ((entry.StartTime.Month - 1) / 3) + 1 == label)
                    .Select(entry => entry.EndTime - entry.StartTime)
                    .Aggregate(TimeSpan.Zero, (total, duration) => total + duration))
                .ToArray();

            return new PeriodReport(
                Array.AsReadOnly(periodLabels),
                Array.AsReadOnly(projects),
                Array.AsReadOnly(totalsByBucket),
                totalsByBucket.Aggregate(TimeSpan.Zero, (total, duration) => total + duration));
        }
    }

    public sealed class ProjectPeriodTotal
    {
        internal ProjectPeriodTotal(string project, IReadOnlyList<TimeSpan> bucketTotals, TimeSpan total)
        {
            Project = project;
            BucketTotals = bucketTotals;
            Total = total;
        }

        public string Project { get; }
        public IReadOnlyList<TimeSpan> BucketTotals { get; }
        public TimeSpan Total { get; }
    }
}
