using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
using UnitTests1;

namespace AssimilationSoftware.TimeKeeper.UnitTests
{
    public class ExpectedHoursServiceTest
    {
        private readonly MockHolidaysMapper _holidayMapperMock;
        private readonly MockWorkPatternMapper _workPatternsMapperMock;
        private readonly ExpectedHoursService _service;

        public ExpectedHoursServiceTest()
        {
            _holidayMapperMock = new MockHolidaysMapper();
            _workPatternsMapperMock = new MockWorkPatternMapper();
            _service = new ExpectedHoursService(_holidayMapperMock, _workPatternsMapperMock);
        }

        [Fact]
        public void GetWorkPattern_ShouldReturnCorrectPattern_WhenPatternExists()
        {
            // Arrange
            var date = new DateTime(2023, 10, 15);
            var workPatterns = new List<DefaultWorkPattern>
            {
                new DefaultWorkPattern { StartDate = new DateTime(2023, 1, 1), EndDate = new DateTime(2023, 12, 31), Name = "Pattern1" },
                new DefaultWorkPattern { StartDate = new DateTime(2023, 10, 1), EndDate = new DateTime(2023, 10, 31), Name = "Pattern2" }
            };
            _workPatternsMapperMock.SaveAll(workPatterns);

            // Act
            var result = _service.GetType().GetMethod("GetWorkPattern", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_service, new object[] { date }) as DefaultWorkPattern;

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Pattern2", result.Name);
        }

        [Fact]
        public void GetWorkPattern_ShouldReturnDefault_WhenNoPatternExists()
        {
            // Arrange
            var date = new DateTime(2023, 10, 15);
            var workPatterns = new List<DefaultWorkPattern>();
            _workPatternsMapperMock.SaveAll(workPatterns);

            // Act
            var result = _service.GetType().GetMethod("GetWorkPattern", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_service, new object[] { date }) as DefaultWorkPattern;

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
                new DefaultWorkPattern { StartDate = new DateTime(2023, 1, 1), EndDate = new DateTime(2023, 12, 31), Name = "Pattern1" }
            };
            _workPatternsMapperMock.SaveAll(workPatterns);

            // Act
            var result = _service.GetType().GetMethod("GetWorkPattern", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_service, new object[] { date }) as DefaultWorkPattern;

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
            _workPatternsMapperMock.SaveAll(workPatterns);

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
            _workPatternsMapperMock.SaveAll(workPatterns);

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
            _holidayMapperMock.SaveAll(new List<Holiday> { holiday });

            // Act
            var result = _service.GetExpectedHours(date);

            // Assert
            Assert.Equal(4, result);
        }
    }
}