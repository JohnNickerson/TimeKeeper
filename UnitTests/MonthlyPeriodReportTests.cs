using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Reports;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class MonthlyPeriodReportTests
    {
        [Fact]
        public void Create_IncludesEntriesWithinTheSurroundingWeekRange()
        {
            var entries = new[]
            {
                Entry("Before", new DateTime(2024, 4, 27)),
                Entry("Start", new DateTime(2024, 4, 28)),
                Entry("MonthEnd", new DateTime(2024, 5, 31)),
                Entry("End", new DateTime(2024, 6, 1)),
                Entry("After", new DateTime(2024, 6, 2))
            };

            var report = PeriodReport.Create(entries, new MonthlyPeriodSelection(2024, 5));

            Assert.Equal(TimeSpan.FromHours(2), report.Total);
        }

        [Fact]
        public void Create_GroupsAndOrdersProjectsAndWeeksWithAccurateTotals()
        {
            var entries = new[]
            {
                Entry("Zulu", new DateTime(2024, 5, 6), 2),
                Entry("Alpha", new DateTime(2024, 5, 8), 3),
                Entry("Zulu", new DateTime(2024, 5, 14), 1),
                Entry("Alpha", new DateTime(2024, 5, 16), 4)
            };

            var report = PeriodReport.Create(entries, new MonthlyPeriodSelection(2024, 5));

            Assert.Equal(new[] { 18, 19 }, report.PeriodLabels);
            Assert.Equal(new[] { "Alpha", "Zulu" }, report.Projects.Select(project => project.Project));
            Assert.Equal(new[] { TimeSpan.FromHours(3), TimeSpan.FromHours(4) }, report.Projects[0].BucketTotals);
            Assert.Equal(TimeSpan.FromHours(7), report.Projects[0].Total);
            Assert.Equal(new[] { TimeSpan.FromHours(2), TimeSpan.FromHours(1) }, report.Projects[1].BucketTotals);
            Assert.Equal(TimeSpan.FromHours(3), report.Projects[1].Total);
            Assert.Equal(new[] { TimeSpan.FromHours(5), TimeSpan.FromHours(5) }, report.BucketTotals);
            Assert.Equal(TimeSpan.FromHours(10), report.Total);
        }

        [Fact]
        public void Create_GroupsProjectsAndMonthsWithinSelectedQuarter()
        {
            var entries = new[]
            {
                Entry("Zulu", new DateTime(2024, 4, 6), 2),
                Entry("Alpha", new DateTime(2024, 4, 8), 3),
                Entry("Zulu", new DateTime(2024, 5, 14), 1),
                Entry("Alpha", new DateTime(2024, 6, 16), 4),
                Entry("Ignored", new DateTime(2024, 7, 2), 5)
            };

            var report = PeriodReport.Create(entries, new QuarterlyPeriodSelection(2024, 2));

            Assert.Equal(new[] { 4, 5, 6 }, report.PeriodLabels);
            Assert.Equal(new[] { "Alpha", "Zulu" }, report.Projects.Select(project => project.Project));
            Assert.Equal(new[] { TimeSpan.FromHours(3), TimeSpan.Zero, TimeSpan.FromHours(4) }, report.Projects[0].BucketTotals);
            Assert.Equal(TimeSpan.FromHours(7), report.Projects[0].Total);
            Assert.Equal(new[] { TimeSpan.FromHours(2), TimeSpan.FromHours(1), TimeSpan.Zero }, report.Projects[1].BucketTotals);
            Assert.Equal(TimeSpan.FromHours(3), report.Projects[1].Total);
            Assert.Equal(new[] { TimeSpan.FromHours(5), TimeSpan.FromHours(1), TimeSpan.FromHours(4) }, report.BucketTotals);
            Assert.Equal(TimeSpan.FromHours(10), report.Total);
        }

        [Fact]
        public void Create_GroupsAndOrdersProjectsAndQuartersWithAccurateTotals()
        {
            var entries = new[]
            {
                Entry("Zulu", new DateTime(2024, 2, 10), 2),
                Entry("Alpha", new DateTime(2024, 3, 5), 3),
                Entry("Zulu", new DateTime(2024, 6, 14), 1),
                Entry("Alpha", new DateTime(2024, 9, 16), 4),
                Entry("Alpha", new DateTime(2024, 10, 25), 5)
            };

            var report = PeriodReport.Create(entries, new YearlyPeriodSelection(2024));

            Assert.Equal(new[] { 1, 2, 3, 4 }, report.PeriodLabels);
            Assert.Equal(new[] { "Alpha", "Zulu" }, report.Projects.Select(project => project.Project));
            Assert.Equal(new[] { TimeSpan.FromHours(3), TimeSpan.Zero, TimeSpan.FromHours(4), TimeSpan.FromHours(5) }, report.Projects[0].BucketTotals);
            Assert.Equal(TimeSpan.FromHours(12), report.Projects[0].Total);
            Assert.Equal(new[] { TimeSpan.FromHours(2), TimeSpan.FromHours(1), TimeSpan.Zero, TimeSpan.Zero }, report.Projects[1].BucketTotals);
            Assert.Equal(TimeSpan.FromHours(3), report.Projects[1].Total);
            Assert.Equal(new[] { TimeSpan.FromHours(5), TimeSpan.FromHours(1), TimeSpan.FromHours(4), TimeSpan.FromHours(5) }, report.BucketTotals);
            Assert.Equal(TimeSpan.FromHours(15), report.Total);
        }

        [Fact]
        public void Create_ReturnsEmptyCollectionsAndZeroTotalsWhenNoEntriesMatch()
        {
            var report = PeriodReport.Create(
                new[] { Entry("Outside", new DateTime(2024, 6, 3)) },
                new MonthlyPeriodSelection(2024, 5));

            Assert.Empty(report.PeriodLabels);
            Assert.Empty(report.Projects);
            Assert.Empty(report.BucketTotals);
            Assert.Equal(TimeSpan.Zero, report.Total);
        }

        [Fact]
        public void Create_ReturnsEmptyCollectionsForQuarterOutsideRange()
        {
            var report = PeriodReport.Create(
                new[] { Entry("Outside", new DateTime(2024, 7, 3)) },
                new QuarterlyPeriodSelection(2024, 2));

            Assert.Empty(report.PeriodLabels);
            Assert.Empty(report.Projects);
            Assert.Empty(report.BucketTotals);
            Assert.Equal(TimeSpan.Zero, report.Total);
        }

        [Fact]
        public void Create_ReturnsEmptyCollectionsForYearOutsideRange()
        {
            var report = PeriodReport.Create(
                new[] { Entry("Outside", new DateTime(2024, 7, 3)) },
                new YearlyPeriodSelection(2025));

            Assert.Empty(report.PeriodLabels);
            Assert.Empty(report.Projects);
            Assert.Empty(report.BucketTotals);
            Assert.Equal(TimeSpan.Zero, report.Total);
        }

        private static TimeLogEntry Entry(string project, DateTime start)
        {
            return new TimeLogEntry
            {
                Project = project,
                StartTime = start,
                EndTime = start.AddHours(1)
            };
        }

        private static TimeLogEntry Entry(string project, DateTime start, int durationHours)
        {
            return new TimeLogEntry
            {
                Project = project,
                StartTime = start,
                EndTime = start.AddHours(durationHours)
            };
        }
    }
}
