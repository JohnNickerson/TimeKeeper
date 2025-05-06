using AssimilationSoftware.TimeKeeper.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using Xunit;
using AssimilationSoftware.PimData.Model;

namespace UnitTests
{
    // TODO: Rewrite in MSTest framework.
    public class ViewModelTests
    {
        [Fact]
        public void Basic_Mock_Mapper_Save()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            mockmapper.Save(new AssimilationSoftware.PimData.Model.TimeLogEntry
            {
                Billable = false,
                Client = "testclient",
                StartTime = nowish.AddHours(-1),
                EndTime = nowish,
                ID = Guid.NewGuid(),
                Note = "testnote",
                Ticket = "testticket"
            });
            Assert.Equal(1, mockmapper.LoadAll().Count);
            Assert.Equal(new TimeSpan(1, 0, 0), (from i in mockmapper.LoadAll() select i.Duration).Sum());
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);

            var vm = new ViewModel(mockmapper, xph);
            Assert.Equal(1, vm.WeekTime.Count());
            Assert.Equal(new TimeSpan(1, 0, 0), (from i in vm.WeekTime select i.Duration).Sum());
        }

        [Fact]
        public void Basic_View_Model_Save()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);
            var vm = new ViewModel(mockmapper, xph);

            vm.Billable = false;
            vm.Client = "testclient";
            vm.Date = nowish;
            vm.EndTime = nowish.AddHours(1);
            vm.Note = "testnote";
            vm.Project = "testticket";
            vm.StartTime = nowish;
            vm.SaveEntry();

            Assert.True(nowish.AddHours(1) - vm.StartDateTime < TimeSpan.FromSeconds(1));
            Assert.Equal("testticket", vm.Project);
            Assert.Equal("testclient", vm.Client);
        }

        /// <summary>
        /// Compare the new LINQ-pivot way of calculating weekly remaining time to the old way.
        /// </summary>
        [Fact]
        public void Compare_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish.Date, xph);
            Assert.Equal(DateTime.Today, core.Date);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish;
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish.AddHours(-1);
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(1, core.ClientHistory.Count);
            Assert.Equal(1, core.WeekTime.Count());
            Assert.Equal(new TimeSpan(1, 0, 0), core.GetTotal());
            Assert.Equal(new TimeSpan(39, 0, 0), core.GetRemainingTime());
        }

        [Fact]
        public void Check_Daily_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish, xph);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish;
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish.AddHours(-1);
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(new TimeSpan(1, 0, 0), core.GetTotal(nowish.DayOfWeek));
            Assert.Equal(new TimeSpan(7, 0, 0), core.GetRemainingTime(nowish.DayOfWeek));
        }

        [Fact]
        public void Check_Projected_Finish_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Today.AddHours(8);
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish, xph);

            core.Billable = false;
            core.Client = "testclient";
            core.StartDateTime = nowish;
            core.EndTime = nowish.AddHours(1);
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(nowish.Date, core.Date);
            Assert.Equal(nowish.AddHours(8), core.GetProjectedEndTime(nowish.DayOfWeek));
        }

        [Fact]
        public void Check_Flex_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Today.AddHours(8);
            while (nowish.DayOfWeek != DayOfWeek.Monday)
            {
                nowish = nowish.AddDays(-1);
            }
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish, xph);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish.AddHours(8).AddMinutes(20);
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish;
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(nowish.DayOfWeek));

            core.Date = nowish.AddDays(1);
            core.DistributeOvertime("testticket");

            Assert.Equal(new TimeSpan(37, 30, 0), core.ExpectedTotal(nowish.GoBackTo(DayOfWeek.Sunday), nowish.GoForthTo(DayOfWeek.Saturday)));
            Assert.Equal(new TimeSpan(8, 0, 0), core.GetTotal(nowish.DayOfWeek));
            Assert.Equal(new TimeSpan(0, 0, 0), core.GetRemainingTime(nowish.DayOfWeek));
            Assert.Equal(new TimeSpan(7, 55, 0), core.GetRemainingTime(nowish.AddDays(1).DayOfWeek));
        }

        [Fact]
        public void Check_Flex_Finish_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Today.AddHours(8);
            while (nowish.DayOfWeek != DayOfWeek.Monday)
            {
                nowish = nowish.AddDays(-1);
            }
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, xph);
            /// Monday:
            ///     8am-8:30am: Admin
            core.Billable = false;
            core.Client = "Inhouse";
            core.StartDateTime = nowish;
            core.EndTime = nowish.AddMinutes(30);
            core.Project = "Admin";
            core.Note = "Email";
            core.SaveEntry();
            ///     8:30am-12pm: Project work
            core.Billable = true;
            core.Client = "Assimilation Software";
            core.EndTime = nowish.Date.AddHours(12);
            core.Project = "TimeKeeper";
            core.Note = "Testing";
            core.SaveEntry();
            ///     12pm-12:30pm: Lunch
            core.StartTime = nowish.Date.AddHours(12).AddMinutes(30);
            ///     12:30-1pm: R&D
            core.Billable = false;
            core.Client = "Inhouse";
            core.EndTime = nowish.Date.AddHours(13);
            core.Project = "R&D";
            core.Note = "Specifying rocket pack requirements";
            core.SaveEntry();
            ///     1pm-4:50pm: Project work
            core.Billable = true;
            core.Client = "Assimilation Software";
            core.EndTime = nowish.Date.AddHours(16).AddMinutes(50);
            core.Project = "TimeKeeper";
            core.Note = "Development";
            core.SaveEntry();
            /// Tuesday:
            ///     Set start time 8am
            nowish = nowish.AddDays(1);
            core.StartDateTime = nowish;

            // Check total worked time for Monday.
            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(DayOfWeek.Monday));
            Assert.Equal(0, core.GetTotal(DayOfWeek.Tuesday).Ticks);

            core.DistributeOvertime("Development");

            // Check total worked time for Monday and Tuesday.
            Assert.Equal(new TimeSpan(8, 0, 0), core.GetTotal(DayOfWeek.Monday));
            Assert.Equal(new TimeSpan(0, 5, 0), core.GetTotal(DayOfWeek.Tuesday));
            ///     Check projected finish time
            Assert.Equal(nowish.Date.AddHours(15).AddMinutes(55), core.GetProjectedEndTime(nowish.DayOfWeek));
            ///     Check daily time remaining
            Assert.Equal(new TimeSpan(7, 55, 0), core.GetRemainingTime(nowish.DayOfWeek));
        }

        /// <summary>
        /// The StartDateTime, StartTime, Date and EndTime properties are all interlinked in funny ways. Make sure they all work as expected.
        /// </summary>
        [Fact]
        public void Check_Date_Setting()
        {
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), 0, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 0);
            var vm = new ViewModel(new MockTimeLogMapper(), xph);
            var nowish = DateTime.Today.AddHours(8);

            vm.StartDateTime = nowish;

            Assert.Equal(nowish, vm.StartDateTime);
            Assert.Equal(nowish.Date, vm.Date);

            vm.EndTime = nowish.AddHours(8);

            Assert.Equal(nowish.AddHours(8), vm.EndTime);
            Assert.Equal(nowish, vm.StartDateTime);
            Assert.Equal(nowish.Date, vm.Date);
            Assert.Equal(nowish, vm.StartTime);
        }

    }
}
