using AssimilationSoftware.PimData.Model;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;

namespace UnitTests1
{
    [TestClass]
    public class HolidaysTests
    {
        [TestMethod]
        public void Check_Friday_Holiday_Zero_Time()
        {
            // Arrange
            var tmap = new MockTimeLogMapper();
            var hmap = new MockHolidaysMapper();
            var xps = new ExpectedHoursService(hmap, 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);
            var vm = new ViewModel(tmap, xps);

            var startdate = DateTime.Today.GoBackTo(DayOfWeek.Monday);
            startdate = new DateTime(startdate.Year, startdate.Month, startdate.Day, 8, 0, 0);
            var tlog = new TimeLogEntry
            {
                Billable = true,
                Client = "Client",
                EndTime = startdate.AddHours(7.5),
                ID = Guid.NewGuid(),
                Note = "Note",
                StartTime = startdate,
                Ticket = "Ticket"
            };
            tmap.Save(tlog);
            for (int x = 0; x < 3; x++)
            {
                tlog.StartTime = tlog.StartTime.AddDays(1);
                tlog.EndTime = tlog.EndTime.AddDays(1);
            }

            hmap.Save(new AssimilationSoftware.TimeKeeper.Core.Model.Holiday { Date = startdate.GoForthTo(DayOfWeek.Friday), ID = Guid.NewGuid(), Title = "Holiday" });
            vm.Refresh();

            // Act
            vm.DistributeOvertime("Project");

            // Assert
            Assert.AreEqual(0, vm.GetRemainingTime(DayOfWeek.Friday));
        }
    }
}
