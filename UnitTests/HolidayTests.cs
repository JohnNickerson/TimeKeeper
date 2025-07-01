using System;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
using UnitTests1;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class HolidaysTests
    {
        [Fact]
        public void Check_Friday_Holiday_Zero_Time()
        {
            // Arrange
            var tmap = new MockTimeLogRepository();
            var hmap = new MockHolidaysMapper();
            var wMapper = new MockWorkPatternMapper();

            var monday = DateTime.Today.GoBackTo(DayOfWeek.Monday);
var friday = monday.GoForthTo(DayOfWeek.Friday);

            wMapper.Save(new DefaultWorkPattern(monday, null, "Default", 7.5m, true));

            var xps = new ExpectedHoursService(hmap, wMapper);
            var vm = new ViewModel(tmap, xps);

            var startdate = new DateTime(monday.Year, monday.Month, monday.Day, 8, 0, 0);
            var tlog = new TimeLogEntry
            {
                Billable = true,
                Client = "Client",
                EndTime = startdate.AddHours(7.5),
                ID = Guid.NewGuid(),
                Note = "Note",
                StartTime = startdate,
                Project = "Ticket"
            };
            tmap.Create(tlog);
            tmap.SaveChanges();
            for (var x = 0; x < 3; x++)
            {
                tlog.StartTime = tlog.StartTime.AddDays(1);
                tlog.EndTime = tlog.EndTime.AddDays(1);
                tlog.ID = Guid.NewGuid();
                tmap.Create(tlog);
            }

            hmap.Save(new Holiday { Date = friday, ID = Guid.NewGuid(), Title = "Holiday", WorkHours = 0 });
            vm.Refresh();

            // Act
            vm.DistributeOvertime();

            // Assert
            Assert.Equal(TimeSpan.Zero, vm.GetRemainingTime(DayOfWeek.Friday));
        }
    }
}
