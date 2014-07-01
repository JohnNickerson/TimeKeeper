using AssimilationSoftware.TimeKeeper.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace UnitTests
{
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

            var vm = new ViewModel(mockmapper);
            Assert.Equal(1, vm.WeekTime.Count());
            Assert.Equal(new TimeSpan(1, 0, 0), (from i in vm.WeekTime select i.Duration).Sum());
        }

        /// <summary>
        /// Compare the new LINQ-pivot way of calculating weekly remaining time to the old way.
        /// </summary>
        [Fact]
        public void Compare_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish.Date);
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

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish);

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

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish.AddHours(1);
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish;
            core.Project = "testticket";
            core.SaveEntry();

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

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper, nowish.AddDays(1));

            core.Date = nowish;
            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish.AddHours(8).AddMinutes(20);
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish;
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(nowish.DayOfWeek));

            core.DistributeOvertime("testticket");

            Assert.Equal(new TimeSpan(40, 0, 0), core.ExpectedTotal());
            Assert.Equal(new TimeSpan(8, 0, 0), core.GetTotal(nowish.DayOfWeek));
            Assert.Equal(new TimeSpan(0, 0, 0), core.GetRemainingTime(nowish.DayOfWeek));
            Assert.Equal(new TimeSpan(7, 55, 0), core.GetRemainingTime(nowish.AddDays(1).DayOfWeek));
        }
    }
}
