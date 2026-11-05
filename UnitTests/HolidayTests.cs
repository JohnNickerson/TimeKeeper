using System;
using System.IO.Abstractions.TestingHelpers;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
using Moq;
using UnitTests1;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class HolidaysTests
    {
        [Fact]
        public void Check_Friday_Holiday_Zero_Time()
        {
            // Arrange
            var tMap = new MockTimeLogRepository();
            var hMap = new MockHolidaysMapper();
            var wMapper = new MockWorkPatternMapper();

            var monday = DateTime.Today.GoBackTo(DayOfWeek.Monday);
            var friday = monday.GoForthTo(DayOfWeek.Friday);

            wMapper.Save(new DefaultWorkPattern(monday, null, "Default", 7.5m, true));

            var xps = new ExpectedHoursService(new MockRepository<Core.Model.Holiday>(), new MockRepository<Core.Model.DefaultWorkPattern>());
            var vm = new ViewModel(tMap, xps);

            var startDate = new DateTime(monday.Year, monday.Month, monday.Day, 8, 0, 0);
            var tLog = new TimeLogEntry
            {
                Billable = true,
                Client = "Client",
                EndTime = startDate.AddHours(7.5),
                ID = Guid.NewGuid(),
                Note = "Note",
                StartTime = startDate,
                Project = "Ticket"
            };
            tMap.Create(tLog);
            tMap.SaveChanges();
            for (var x = 0; x < 3; x++)
            {
                tLog.StartTime = tLog.StartTime.AddDays(1);
                tLog.EndTime = tLog.EndTime.AddDays(1);
                tLog.ID = Guid.NewGuid();
                tMap.Create(tLog);
            }

            hMap.Save(new Holiday { Date = friday, ID = Guid.NewGuid(), Title = "Holiday", WorkHours = 0 });
            vm.Refresh();

            // Act

            // Assert
            Assert.Equal(TimeSpan.Zero, vm.GetRemainingTime(friday));
        }

        [Fact]
        public void Holiday_Mapper_Round_Trip()
        {
            // Arrange
            var holidayMapper = new HolidaysCsvMapper(".", "holidays-MACHINE.csv", new MockFileSystem());
            var holiday = new Holiday()
            {
                Date = DateTime.Today,
                ID = Guid.NewGuid(),
                IsDeleted = false,
                MergeRevision = null,
                PrevRevision = null,
                RevisionGuid = Guid.NewGuid(),
                Title = "Persimmon Day",
                WorkedFromHome = true,
                WorkHours = 7.25M
            };

            // Act
            holidayMapper.Insert(holiday);
            var holidayRead = holidayMapper.FindAll().First();

            // Assert all values are equal
            Assert.Equal(holiday.Date, holidayRead.Date);
            Assert.Equal(holiday.ID, holidayRead.ID);
            Assert.Equal(holiday.IsDeleted, holidayRead.IsDeleted);
            Assert.Equal(holiday.MergeRevision, holidayRead.MergeRevision);
            Assert.Equal(holiday.PrevRevision, holidayRead.PrevRevision);
            Assert.Equal(holiday.RevisionGuid, holidayRead.RevisionGuid);
            Assert.Equal(holiday.Title, holidayRead.Title);
            Assert.Equal(holiday.WorkedFromHome, holidayRead.WorkedFromHome);
            Assert.Equal(holiday.WorkHours, holidayRead.WorkHours);
        }
    }
}
