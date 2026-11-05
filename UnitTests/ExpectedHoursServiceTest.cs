using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
using UnitTests1;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class ExpectedHoursServiceTest
    {
        private readonly MockRepository<Holiday> _holidayRepo;
        private readonly MockRepository<DefaultWorkPattern> _workPatternsRepo;
        private readonly ExpectedHoursService _service;

        public ExpectedHoursServiceTest()
        {
            _holidayRepo = new MockRepository<Holiday>();
            _workPatternsRepo = new MockRepository<DefaultWorkPattern>();
            _service = new ExpectedHoursService(_holidayRepo, _workPatternsRepo);
        }

        [Fact]
        public void GetWorkPattern_ShouldReturnCorrectPattern_WhenPatternExists()
        {
            // Arrange
            var date = new DateTime(2023, 10, 15);
            var workPatterns = new List<DefaultWorkPattern>
            {
                new DefaultWorkPattern(new DateTime(2023, 1, 1), new DateTime(2023, 12, 31), "Pattern1", 8, true),
                new DefaultWorkPattern(new DateTime(2023, 10, 1), new DateTime(2023, 10, 31), "Pattern2", 8, true)
            };
            foreach (var wp in workPatterns) _workPatternsRepo.Create(wp);

            // Act
            var result = _service.GetWorkPattern(date);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Pattern2", result.Name);
        }

        [Fact]
        public void GetWorkPattern_ShouldReturnDefault_WhenNoPatternExists()
        {
            // Arrange
            var date = new DateTime(2023, 10, 15);
            // no patterns created - repository remains empty

            // Act
            var result = _service.GetWorkPattern(date);

            // Assert
            Assert.NotNull(result);
        }

        [Fact]
        public void GetWorkPattern_ShouldCallRefresh_WhenWorkPatternsIsNull()
        {
            // Arrange
            var date = new DateTime(2023, 10, 15);
            var workPatterns = new List<DefaultWorkPattern>
            {
                new DefaultWorkPattern(new DateTime(2023, 1, 1), new DateTime(2023, 12, 31), "Pattern1", 8, true)
            };
            foreach (var wp in workPatterns) _workPatternsRepo.Create(wp);

            // Act
            var result = _service.GetWorkPattern(date);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Pattern1", result.Name);
        }

        [Fact]
        public void SetWfh_ShouldSetWorkFromHomeCorrectly()
        {
            // Arrange
            var date = new DateTime(2023, 10, 16);
            var workPatterns = new List<DefaultWorkPattern>
            {
                new DefaultWorkPattern(new DateTime(2023, 1, 1), new DateTime(2023, 12, 31), "Pattern1", 8, false )
            };
            foreach (var wp in workPatterns) _workPatternsRepo.Create(wp);

            // Act
            _service.SetWfh(date, true);

            // Assert
            var pattern = _service.GetExpectedWfh(date);
            Assert.True(pattern);
        }

        [Fact]
        public void SetWfh_TitleShouldBeInOffice_WhenSetToFalse()
        {
            // Arrange
            var date = new DateTime(2023, 10, 16);
            var workPatterns = new List<DefaultWorkPattern>
            {
                new DefaultWorkPattern(new DateTime(2023, 1, 1), new DateTime(2023, 12, 31), "Pattern1", 8, true )
            };
            foreach (var wp in workPatterns) _workPatternsRepo.Create(wp);

            // Act
            _service.SetWfh(date, false);

            // Assert
            var pattern = _service.GetExpectedWfh(date);
            Assert.False(pattern);
            var title = _service.GetHoliday(date)?.Title;
            Assert.Equal("In Office", title);
        }

        [Fact]
        public void GetExpectedHours_ShouldReturnHolidayHours_WhenHolidayExists()
        {
            // Arrange
            var date = new DateTime(2023, 10, 17);
            var holiday = new Holiday { Date = date, WorkHours = 4 };
            _holidayRepo.Create(holiday);

            // Act
            var result = _service.GetExpectedHours(date);

            // Assert
            Assert.Equal(4M, result);
        }
    }
}