using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using UnitTests1;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class ViewModelTests
    {
        private MockWorkPatternMapper fortyHourWeek;

        public ViewModelTests()
        {
            fortyHourWeek = new MockWorkPatternMapper();
            fortyHourWeek.Save(
                new DefaultWorkPattern(DateTime.MinValue, DateTime.MaxValue, "test-hours", 8, true)
            );
        }

        [Fact]
        public void Basic_Mock_Mapper_Save()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            mockmapper.Save(
                new TimeLogEntry
                {
                    Billable = false,
                    Client = "testclient",
                    StartTime = nowish.AddHours(-1),
                    EndTime = nowish,
                    ID = Guid.NewGuid(),
                    Note = "testnote",
                    Project = "testticket"
                }
            );
            Assert.Single(mockmapper.LoadAll());
            Assert.Equal(
                new TimeSpan(1, 0, 0),
                (from i in mockmapper.LoadAll() select i.Duration()).Sum()
            );
        }

        [Fact]
        public void Basic_View_Model_Save()
        {
            var nowish = DateTime.Now;
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), fortyHourWeek);
            var vm = new ViewModel(new MockTimeLogRepository(), xph);

            TimeLogEntry model =
                new()
                {
                    Billable = false,
                    Client = "testclient",
                    StartTime = nowish.AddHours(-1),
                    EndTime = nowish,
                    ID = Guid.NewGuid(),
                    Note = "testnote",
                    Project = "testticket"
                };
            vm.SaveEntry(model);

            Assert.Equal("testticket", model.Project);
            Assert.Equal("testclient", model.Client);
            Assert.Single(vm.WeekTime);
            Assert.Equal(new TimeSpan(1, 0, 0), (from i in vm.WeekTime select i.Duration()).Sum());
        }

        /// <summary>
        /// Compare the new LINQ-pivot way of calculating weekly remaining time to the old way.
        /// </summary>
        [Fact]
        public void Compare_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), fortyHourWeek);

            var core = new ViewModel(new MockTimeLogRepository(), nowish.Date, xph);
            Assert.Equal(DateTime.Today, core.Date);

            TimeLogEntry model =
                new()
                {
                    Billable = false,
                    Client = "testclient",
                    StartTime = nowish.AddHours(-1),
                    EndTime = nowish,
                    ID = Guid.NewGuid(),
                    Note = "testnote",
                    Project = "testticket"
                };
            core.SaveEntry(model);

            Assert.Single(core.ClientHistory);
            Assert.Single(core.WeekTime);
            Assert.Equal(new TimeSpan(1, 0, 0), core.GetTotal());
            Assert.Equal(new TimeSpan(39, 0, 0), core.GetRemainingTime());
        }

        [Fact]
        public void Check_Daily_Remaining_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Now;
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), fortyHourWeek);

            var core = new ViewModel(new MockTimeLogRepository(), nowish, xph);

            TimeLogEntry model =
                new()
                {
                    Billable = false,
                    Client = "testclient",
                    StartTime = nowish.AddHours(-1),
                    EndTime = nowish,
                    ID = Guid.NewGuid(),
                    Note = "testnote",
                    Project = "testticket"
                };
            core.SaveEntry(model);

            Assert.Equal(new TimeSpan(1, 0, 0), core.GetTotal(nowish.DayOfWeek));
            Assert.Equal(new TimeSpan(7, 0, 0), core.GetRemainingTime(nowish.DayOfWeek));
        }

        [Fact]
        public void Check_Projected_Finish_Time()
        {
            var mockmapper = new MockTimeLogMapper();
            var nowish = DateTime.Today.AddHours(8);
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), fortyHourWeek);

            var core = new ViewModel(new MockTimeLogRepository(), nowish, xph);

            TimeLogEntry timeLogEntry =
                new()
                {
                    Billable = false,
                    Client = "testclient",
                    StartTime = nowish.AddHours(-1),
                    EndTime = nowish,
                    ID = Guid.NewGuid(),
                    Note = "testnote",
                    Project = "testticket"
                };
            core.SaveEntry(timeLogEntry);

            Assert.Equal(nowish.Date, core.Date);
            Assert.Equal(nowish.AddHours(7), core.GetProjectedEndTime(nowish.DayOfWeek));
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
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), fortyHourWeek);

            var core = new ViewModel(new MockTimeLogRepository(), nowish, xph);

            TimeLogEntry timeLogEntry =
                new()
                {
                    Billable = false,
                    Client = "testclient",
                    StartTime = nowish,
                    EndTime = nowish.AddHours(8).AddMinutes(20),
                    ID = Guid.NewGuid(),
                    Note = "testnote",
                    Project = "testticket"
                };
            core.SaveEntry(timeLogEntry);

            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(nowish.DayOfWeek));

            core.Date = nowish.AddDays(1);
            core.DistributeOvertime();

            Assert.Equal(
                new TimeSpan(40, 0, 0),
                core.GetExpectedHours(
                    nowish.GoBackTo(DayOfWeek.Sunday),
                    nowish.GoForthTo(DayOfWeek.Saturday)
                )
            );
            Assert.Equal(new TimeSpan(8, 0, 0), core.GetTotal(nowish.DayOfWeek));
            Assert.Equal(new TimeSpan(0, 0, 0), core.GetRemainingTime(nowish.DayOfWeek));
            Assert.Equal(
                new TimeSpan(7, 55, 0),
                core.GetRemainingTime(nowish.AddDays(1).DayOfWeek)
            );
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
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), fortyHourWeek);

            var core = new ViewModel(new MockTimeLogRepository(), xph);
            /// Monday:
            ///     8am-8:30am: Admin
            TimeLogEntry morningAdmin =
                new()
                {
                    Billable = false,
                    Client = "Inhouse",
                    StartTime = nowish,
                    EndTime = nowish.AddMinutes(30),
                    ID = Guid.NewGuid(),
                    Note = "Email",
                    Project = "Admin"
                };
            core.SaveEntry(morningAdmin);
            ///     8:30am-12pm: Project work
            TimeLogEntry morningProject =
                new()
                {
                    Billable = true,
                    Client = "Assimilation Software",
                    StartTime = nowish.AddMinutes(30),
                    EndTime = nowish.Date.AddHours(12),
                    ID = Guid.NewGuid(),
                    Note = "Development",
                    Project = "TimeKeeper"
                };
            core.SaveEntry(morningProject);
            ///     12pm-12:30pm: Lunch
            ///     12:30-1pm: R&D
            TimeLogEntry rndProject =
                new()
                {
                    Billable = false,
                    Client = "Inhouse",
                    StartTime = nowish.Date.AddHours(12).AddMinutes(30),
                    EndTime = nowish.Date.AddHours(13),
                    ID = Guid.NewGuid(),
                    Note = "Research",
                    Project = "R&D"
                };
            core.SaveEntry(rndProject);
            ///     1pm-4:50pm: Project work
            TimeLogEntry afternoonProject =
                new()
                {
                    Billable = true,
                    Client = "Assimilation Software",
                    StartTime = nowish.Date.AddHours(13),
                    EndTime = nowish.Date.AddHours(16).AddMinutes(50),
                    ID = Guid.NewGuid(),
                    Note = "Development",
                    Project = "TimeKeeper"
                };
            core.SaveEntry(afternoonProject);
            /// Tuesday:
            ///     Set start time 8am
            nowish = nowish.AddDays(1);
            core.StartDateTime = nowish;

            // Check total worked time for Monday.
            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(DayOfWeek.Monday));
            Assert.Equal(0, core.GetTotal(DayOfWeek.Tuesday).Ticks);

            core.DistributeOvertime();

            // Check total worked time for Monday and Tuesday.
            Assert.Equal(new TimeSpan(8, 0, 0), core.GetTotal(DayOfWeek.Monday));
            Assert.Equal(new TimeSpan(0, 5, 0), core.GetTotal(DayOfWeek.Tuesday));
            ///     Check projected finish time
            Assert.Equal(
                nowish.Date.AddHours(15).AddMinutes(55),
                core.GetProjectedEndTime(nowish.DayOfWeek)
            );
            ///     Check daily time remaining
            Assert.Equal(new TimeSpan(7, 55, 0), core.GetRemainingTime(nowish.DayOfWeek));
        }

        /// <summary>
        /// The StartDateTime, StartTime, Date and EndTime properties are all interlinked in funny ways. Make sure they all work as expected.
        /// </summary>
        [Fact]
        public void Check_Date_Setting()
        {
            var xph = new ExpectedHoursService(new MockHolidaysMapper(), fortyHourWeek);
            var vm = new ViewModel(new MockTimeLogRepository(), xph);
            var nowish = DateTime.Today.AddHours(8);

            vm.StartDateTime = nowish;

            Assert.Equal(nowish, vm.StartDateTime);
            Assert.Equal(nowish.Date, vm.Date);

            Assert.Equal(nowish, vm.StartDateTime);
            Assert.Equal(nowish.Date, vm.Date);
        }
    }
}
