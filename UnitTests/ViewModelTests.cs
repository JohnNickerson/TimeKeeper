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
        private MockRepository<DefaultWorkPattern> fortyHourWeekRepo = new MockRepository<DefaultWorkPattern>();

        public ViewModelTests()
        {
            fortyHourWeekRepo.Create(new DefaultWorkPattern(DateTime.MinValue, DateTime.MaxValue, "test-hours", 8, true));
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
            Assert.Single(vm.GetWeekTime(nowDateTime, nowDateTime.AddDays(6)));
            Assert.Equal(new TimeSpan(1, 0, 0), (from i in vm.GetWeekTime(nowDateTime, nowDateTime.AddDays(6)) select i.Duration()).Sum());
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

            Assert.Single(core.GetClientHistory(core.HistoryLength));
            Assert.Single(core.GetWeekTime(nowDateTime.Date, nowDateTime.Date.AddDays(6)));
            Assert.Equal(new TimeSpan(1, 0, 0), core.GetTotal());
            Assert.Equal(new TimeSpan(39, 0, 0), core.GetRemainingWeeklyTime(nowDateTime));
        }

        [Fact]
        public void Check_Daily_Remaining_Time()
        {
            var nowDateTime = DateTime.Now.GoBackTo(DayOfWeek.Monday);
            var mockHolidaysRepository = new MockRepository<Holiday>();
            var mockWorkPatternRepository = new MockRepository<DefaultWorkPattern>();
            mockWorkPatternRepository.Create(new DefaultWorkPattern(DateTime.MinValue, DateTime.MaxValue, "test-hours", 8, true));
            var xph = new ExpectedHoursService(mockHolidaysRepository, mockWorkPatternRepository);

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
            var nowDateTime = DateTime.Today.GoBackTo(DayOfWeek.Monday).AddHours(8);
            var mockHolidaysRepository = new MockRepository<Holiday>();
            var mockWorkPatternRepository = new MockRepository<DefaultWorkPattern>();
            mockWorkPatternRepository.Create(new DefaultWorkPattern(DateTime.MinValue, DateTime.MaxValue, "test-hours", 8, true));
            var xph = new ExpectedHoursService(mockHolidaysRepository, mockWorkPatternRepository);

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

            Assert.Equal(
                new TimeSpan(40, 0, 0),
                core.GetExpectedHours(
                    nowDateTime.GoBackTo(DayOfWeek.Sunday),
                    nowDateTime.GoForthTo(DayOfWeek.Saturday)
                )
            );
            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(nowDateTime));
            Assert.Equal(new TimeSpan(0, -20, 0), core.GetRemainingTime(nowDateTime));
            Assert.Equal(
                new TimeSpan(8, 0, 0),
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
            core.SaveEntry(
                new TimeLogEntry
                {
                    Billable = false,
                    Client = "testClient",
                    StartTime = nowDateTime.AddDays(1), // Tuesday at 8am
                    EndTime = nowDateTime.AddDays(1).AddMinutes(15),
                    ID = Guid.NewGuid(),
                    Note = "testNote",
                    Project = "testTicket"
                }
            );

            // Check total worked time for Monday.
            Assert.Equal(new TimeSpan(8, 20, 0), core.GetTotal(nowDateTime));

            ///     Check projected finish time
            Assert.Equal(
                nowDateTime.Date.AddHours(16).AddMinutes(30),
                core.GetProjectedEndTime(nowDateTime)
            );
            ///     Check daily time remaining
            Assert.Equal(TimeSpan.FromMinutes(-20), core.GetRemainingTime(nowDateTime));
        }
    }
}
