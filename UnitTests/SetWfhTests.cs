using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
using UnitTests1;
using Xunit;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{

    public class SetWfhTests : IDisposable
    {
        private readonly string _tempDir;

        public SetWfhTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"TimeKeeperTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(_tempDir);
        }

        [Fact]
        public void SetWfh_NewDay_AddsHolidayRecord()
        {
            // Arrange
            var date = new DateTime(2024, 1, 15, 9, 0, 0); // Monday
            var mockRepo = new MockRepository<Holiday>();
            var mockWorkPatternRepo = new MockRepository<DefaultWorkPattern>();
            mockWorkPatternRepo.Create(new DefaultWorkPattern(date, null, "Default", 8m, false));

            var xhs = new ExpectedHoursService(mockRepo, mockWorkPatternRepo);

            // Act
            xhs.SetWfh(date, true);

            // Assert
            var holidays = mockRepo.FindAll().ToList();
            Assert.Single(holidays);
            var savedHoliday = holidays[0];
            Assert.Equal(date.Date, savedHoliday.Date.Date);
            Assert.True(savedHoliday.WorkedFromHome);
            Assert.Equal("WFH", savedHoliday.Title);
        }

        [Fact]
        public void SetWfh_DateRange_AddsMultipleHolidays()
        {
            // Arrange
            var startDate = new DateTime(2024, 1, 15); // Monday
            var endDate = new DateTime(2024, 1, 17);   // Wednesday
            var mockRepo = new MockRepository<Holiday>();
            var mockWorkPatternRepo = new MockRepository<DefaultWorkPattern>();
            mockWorkPatternRepo.Create(new DefaultWorkPattern(startDate, null, "Default", 8m, false));

            var xhs = new ExpectedHoursService(mockRepo, mockWorkPatternRepo);

            // Act
            xhs.SetWfh(startDate, true);
            xhs.SetWfh(startDate.AddDays(1), true);
            xhs.SetWfh(endDate, true);

            // Assert
            var holidays = mockRepo.FindAll().ToList();
            Assert.Equal(3, holidays.Count);
            Assert.All(holidays, h => Assert.True(h.WorkedFromHome));
        }

        [Fact]
        public void SetWfh_RemoveFlag_SavesInOfficeStatus()
        {
            // Arrange
            var date = new DateTime(2024, 1, 15);
            var mockRepo = new MockRepository<Holiday>();
            var mockWorkPatternRepo = new MockRepository<DefaultWorkPattern>();
            mockWorkPatternRepo.Create(new DefaultWorkPattern(date, null, "Default", 8m, false));

            var xhs = new ExpectedHoursService(mockRepo, mockWorkPatternRepo);

            // Act - First set WFH, then set to non-WFH with non-default hours so it doesn't just clear the record
            xhs.SetWfh(date, true);
            // Re-fetch record or set override hours to ensure record persists
            xhs.SetExpectedHoursOverride("Custom", date, 4m, true);
            xhs.SetWfh(date, false);

            // Assert
            var holidays = mockRepo.FindAll().ToList();
            Assert.NotEmpty(holidays);
            Assert.Single(holidays);
            var holiday = holidays.FirstOrDefault(h => h.Date == date.Date);
            Assert.NotNull(holiday);
            Assert.False(holiday.WorkedFromHome);
        }

        [Fact]
        public void SetWfh_MultipleCallsSameDay_ReplacesExistingRecord()
        {
            // Arrange
            var date = new DateTime(2024, 1, 15);
            var mockRepo = new MockRepository<Holiday>();
            var mockWorkPatternRepo = new MockRepository<DefaultWorkPattern>();
            mockWorkPatternRepo.Create(new DefaultWorkPattern(date, null, "Default", 8m, false));

            var xhs = new ExpectedHoursService(mockRepo, mockWorkPatternRepo);

            // Act
            xhs.SetExpectedHoursOverride("Half Day", date, 4m, true);
            xhs.SetWfh(date, false); // Update existing record

            // Assert
            var holidays = mockRepo.FindAll().ToList();
            Assert.Single(holidays);
            Assert.False(holidays[0].WorkedFromHome);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }
        }
    }
}