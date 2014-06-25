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
        /// <summary>
        /// Compare the new LINQ-pivot way of calculating weekly remaining time to the old way.
        /// </summary>
        [Fact]
        public void Compare_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish;
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish.AddHours(-1);
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(1, core.WeeklySummary.ProjectTime.Count());
            Assert.Equal(new TimeSpan(1, 0, 0), core.WeeklySummary.TotalTime);
            Assert.Equal(new TimeSpan(39, 0, 0), core.WeeklySummary.RemainingTime);
        }

        [Fact]
        public void Check_Weekly_Row_Total()
        {
            var timerow = new WeeklyRow
            {
                Monday = new TimeSpan(1, 0, 0)
            };

            Assert.Equal(new TimeSpan(1, 0, 0), timerow.Monday);
            Assert.Equal(new TimeSpan(1, 0, 0), timerow.Total);
        }

        [Fact]
        public void Check_Weekly_Grand_Total()
        {
            var timerow = new WeeklyRow
            {
                Monday = new TimeSpan(1, 0, 0)
            };

            var timeweek = new WeeklyTimesheet();
            timeweek.ProjectTime.Add("pretendproject", timerow);

            Assert.Equal(new TimeSpan(1, 0, 0), timeweek.TotalTime);
        }

        [Fact]
        public void Check_Daily_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish;
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish.AddHours(-1);
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(1, core.WeeklySummary.ProjectTime.Count());
            Assert.Equal(new TimeSpan(1, 0, 0), core.WeeklySummary.DailyTime[nowish.DayOfWeek]);
            Assert.Equal(new TimeSpan(7, 0, 0), core.WeeklySummary.DailyRemainingTime[nowish.DayOfWeek]);
        }

        [Fact]
        public void Check_Projected_Finish_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Today.AddHours(8);

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish.AddHours(1);
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish;
            core.Project = "testticket";
            core.SaveEntry();

            Assert.Equal(1, core.WeeklySummary.ProjectTime.Count());
            Assert.Equal(nowish.AddHours(8), core.WeeklySummary.ExpectedFinishTime);
        }

        [Fact]
        public void Check_Flex_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Today.AddHours(8);

            var core = new AssimilationSoftware.TimeKeeper.Core.ViewModel(mockmapper);

            core.Billable = false;
            core.Client = "testclient";
            core.EndTime = nowish.AddHours(8).AddMinutes(20);
            core.ID = Guid.NewGuid();
            core.Note = "testnote";
            core.StartTime = nowish;
            core.Project = "testticket";
            core.SaveEntry();
            core.FlexTime("testticket");

            Assert.Equal(1, core.WeeklySummary.ProjectTime.Count());
            Assert.Equal(new TimeSpan(0, 0, 0), core.WeeklySummary.DailyRemainingTime[nowish.DayOfWeek]);
            Assert.Equal(new TimeSpan(7, 40, 0), core.WeeklySummary.DailyRemainingTime[nowish.AddDays(1).DayOfWeek]);
        }
    }
}
