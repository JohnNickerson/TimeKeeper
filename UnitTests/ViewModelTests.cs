using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using UnitTests1;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Model;
using Moq;
using AssimilationSoftware.Maroon.Repositories;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class ViewModelTests
    {
        private MockWorkPatternMapper fortyHourWeek;
        private MockRepository<DefaultWorkPattern> fortyHourWeekRepo = new MockRepository<DefaultWorkPattern>();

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
            var mockMapper = new MockTimeLogMapper();
            var nowDateTime = DateTime.Now;
            mockMapper.Save(
                new TimeLogEntry
                {
                    Billable = false,
                    Client = "testClient",
                    StartTime = nowDateTime.AddHours(-1),
                    EndTime = nowDateTime,
                    ID = Guid.NewGuid(),
                    Note = "testNote",
                    Project = "testTicket"
                }
            );
            Assert.Single(mockMapper.LoadAll());
            Assert.Equal(
                new TimeSpan(1, 0, 0),
                (from i in mockMapper.LoadAll() select i.Duration()).Sum()
            );
        }

        [Fact]
        public void Basic_View_Model_Save()
        {
            var nowDateTime = DateTime.Now;
            var xph = new ExpectedHoursService(new MockRepository<Holiday>(), fortyHourWeekRepo);
            var vm = new ViewModel(new MockTimeLogRepository(), xph);

            TimeLogEntry model =
                new()
                {
                    Billable = false,
                    Client = "testClient",
                    StartTime = nowDateTime.AddHours(-1),
                    EndTime = nowDateTime,
                    ID = Guid.NewGuid(),
                    Note = "testNote",
                    Project = "testTicket"
                };
            vm.SaveEntry(model);

            Assert.Equal("testTicket", model.Project);
            Assert.Equal("testClient", model.Client);
            Assert.Single(vm.WeekTime);
            Assert.Equal(new TimeSpan(1, 0, 0), (from i in vm.WeekTime select i.Duration()).Sum());
        }

        /// <summary>
        /// Compare the new LINQ-pivot way of calculating weekly remaining time to the old way.
        /// </summary>
        [Fact]
        public void Compare_Remaining_Time()
        {
            var nowDateTime = DateTime.Now;
            var xph = new ExpectedHoursService(new MockRepository<Holiday>(), fortyHourWeekRepo);

            var core = new ViewModel(new MockTimeLogRepository(), nowDateTime.Date, xph);
            Assert.Equal(DateTime.Today, core.Date);

            TimeLogEntry model =
                new()
                {
                    Billable = false,
                    Client = "testClient",
                    StartTime = nowDateTime.AddHours(-1),
                    EndTime = nowDateTime,
                    ID = Guid.NewGuid(),
                    Note = "testNote",
                    Project = "testTicket"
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
            var nowDateTime = DateTime.Now;
            var xph = new ExpectedHoursService(new MockRepository<Holiday>(), fortyHourWeekRepo);

            var core = new ViewModel(new MockTimeLogRepository(), nowDateTime, xph);

            TimeLogEntry model =
                new()
                {
                    Billable = false,
                    Client = "testClient",
                    StartTime = nowDateTime.AddHours(-1),
                    EndTime = nowDateTime,
                    ID = Guid.NewGuid(),
                    Note = "testNote",
                    Project = "testTicket"
                };
            core.SaveEntry(model);

            Assert.Equal(new TimeSpan(1, 0, 0), core.GetTotal(nowDateTime));
            Assert.Equal(new TimeSpan(7, 0, 0), core.GetRemainingTime(nowDateTime));
        }

        [Fact]
        public void Check_Projected_Finish_Time()
        {
            var nowDateTime = DateTime.Today.AddHours(8);
            var xph = new ExpectedHoursService(new MockRepository<Holiday>(), fortyHourWeekRepo);

            var core = new ViewModel(new MockTimeLogRepository(), nowDateTime, xph);

            TimeLogEntry timeLogEntry =
                new()
                {
                    Billable = false,
                    Client = "testClient",
                    StartTime = nowDateTime.AddHours(-1),
                    EndTime = nowDateTime,
                    ID = Guid.NewGuid(),
                    Note = "testNote",
                    Project = "testTicket"
                };
            core.SaveEntry(timeLogEntry);

            Assert.Equal(nowDateTime.Date, core.Date);
            Assert.Equal(nowDateTime.AddHours(7), core.GetProjectedEndTime(nowDateTime));
        }

        [Fact]
        public void Check_Flex_Time()
        {
            var nowDateTime = DateTime.Today.AddHours(8);
            while (nowDateTime.DayOfWeek != DayOfWeek.Monday)
            {
                nowDateTime = nowDateTime.AddDays(-1);
            }
            var xph = new ExpectedHoursService(new MockRepository<Holiday>(), fortyHourWeekRepo);

            var core = new ViewModel(new MockTimeLogRepository(), nowDateTime, xph);

            TimeLogEntry timeLogEntry =
                new()
                {
                    Billable = false,
                    Client = "testClient",
                    StartTime = nowDateTime,
                    EndTime = nowDateTime.AddHours(8).AddMinutes(20),
                    ID = Guid.NewGuid(),
                    Note = "testNote",
                    Project = "testTicket"
                };
            core.SaveEntry(timeLogEntry);

            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(nowDateTime));

            core.Date = nowDateTime.AddDays(1);
            core.DistributeOvertime(nowDateTime.GoBackTo(DayOfWeek.Sunday), nowDateTime.GoForthTo(DayOfWeek.Saturday));

            Assert.Equal(
                new TimeSpan(40, 0, 0),
                core.GetExpectedHours(
                    nowDateTime.GoBackTo(DayOfWeek.Sunday),
                    nowDateTime.GoForthTo(DayOfWeek.Saturday)
                )
            );
            Assert.Equal(new TimeSpan(8, 0, 0), core.GetTotal(nowDateTime));
            Assert.Equal(new TimeSpan(0, 0, 0), core.GetRemainingTime(nowDateTime));
            Assert.Equal(
                new TimeSpan(7, 55, 0),
                core.GetRemainingTime(nowDateTime.AddDays(1))
            );
        }

        [Fact]
        public void Check_Flex_Finish_Time()
        {
            var nowDateTime = DateTime.Today.AddHours(8);
            while (nowDateTime.DayOfWeek != DayOfWeek.Monday)
            {
                nowDateTime = nowDateTime.AddDays(-1);
            }
            var xph = new ExpectedHoursService(new SingleShardRepository<Holiday>(new MockHolidaysMapper()), fortyHourWeekRepo);

            var core = new ViewModel(new MockTimeLogRepository(), xph);
            /// Monday:
            ///     8am-8:30am: Admin
            TimeLogEntry morningAdmin =
                new()
                {
                    Billable = false,
                    Client = "InHouse",
                    StartTime = nowDateTime,
                    EndTime = nowDateTime.AddMinutes(30),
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
                    StartTime = nowDateTime.AddMinutes(30),
                    EndTime = nowDateTime.Date.AddHours(12),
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
                    Client = "InHouse",
                    StartTime = nowDateTime.Date.AddHours(12).AddMinutes(30),
                    EndTime = nowDateTime.Date.AddHours(13),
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
                    StartTime = nowDateTime.Date.AddHours(13),
                    EndTime = nowDateTime.Date.AddHours(16).AddMinutes(50),
                    ID = Guid.NewGuid(),
                    Note = "Development",
                    Project = "TimeKeeper"
                };
            core.SaveEntry(afternoonProject);
            /// Tuesday:
            ///     Set start time 8am
            core.StartDateTime = nowDateTime.AddDays(1);

            // Check total worked time for Monday.
            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(nowDateTime));
            Assert.Equal(0, core.GetTotal(nowDateTime.AddDays(1)).Ticks);

            core.DistributeOvertime(
            nowDateTime.GoBackTo(DayOfWeek.Monday),
            nowDateTime.GoForthTo(DayOfWeek.Friday)
            );

            // Check total worked time for Monday and Tuesday.
            Assert.Equal(new TimeSpan(8, 0, 0), core.GetTotal(nowDateTime));
            Assert.Equal(new TimeSpan(0, 5, 0), core.GetTotal(nowDateTime.AddDays(1)));
            ///     Check projected finish time
            Assert.Equal(
                nowDateTime.Date.AddHours(15).AddMinutes(55),
                core.GetProjectedEndTime(nowDateTime)
            );
            ///     Check daily time remaining
            Assert.Equal(new TimeSpan(7, 55, 0), core.GetRemainingTime(nowDateTime));
        }

        /// <summary>
        /// The StartDateTime, StartTime, Date and EndTime properties are all interlinked in funny ways. Make sure they all work as expected.
        /// </summary>
        [Fact]
        public void Check_Date_Setting()
        {
            
            var xph = new ExpectedHoursService(new MockRepository<Holiday>(), fortyHourWeekRepo);
            var vm = new ViewModel(new MockTimeLogRepository(), xph);
            var nowDateTime = DateTime.Today.AddHours(8);

            vm.StartDateTime = nowDateTime;

            Assert.Equal(nowDateTime, vm.StartDateTime);
            Assert.Equal(nowDateTime.Date, vm.Date);

            Assert.Equal(nowDateTime, vm.StartDateTime);
            Assert.Equal(nowDateTime.Date, vm.Date);
        }
    }
}
