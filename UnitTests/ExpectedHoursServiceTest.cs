using System;
using System.Collections.Generic;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;
using Moq;
using Xunit;

namespace AssimilationSoftware.TimeKeeper.Core.Tests.DAL
{
    public class ExpectedHoursServiceTest
    {
        private readonly Mock<IMapper<Holiday>> _holidayMapperMock;
        private readonly Mock<IMapper<DefaultWorkPattern>> _workPatternsMapperMock;
        private readonly ExpectedHoursService _service;

        public ExpectedHoursServiceTest()
        {
            _holidayMapperMock = new Mock<IMapper<Holiday>>();
            _workPatternsMapperMock = new Mock<IMapper<DefaultWorkPattern>>();
            _service = new ExpectedHoursService(_holidayMapperMock.Object, _workPatternsMapperMock.Object);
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
            _workPatternsMapperMock.Setup(m => m.LoadAll()).Returns(workPatterns);

            // Act
            var result = _service.GetType().GetMethod("GetWorkPattern", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_service, new object[] { date }) as DefaultWorkPattern;

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Pattern2", result.Name);
        }

        [Fact]
        public void GetWorkPattern_ShouldReturnNull_WhenNoPatternExists()
        {
            // Arrange
            var date = new DateTime(2023, 10, 15);
            var workPatterns = new List<DefaultWorkPattern>();
            _workPatternsMapperMock.Setup(m => m.LoadAll()).Returns(workPatterns);

            // Act
            var result = _service.GetType().GetMethod("GetWorkPattern", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_service, new object[] { date }) as DefaultWorkPattern;

            // Assert
            Assert.Null(result);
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
            _workPatternsMapperMock.Setup(m => m.LoadAll()).Returns(workPatterns);

            // Act
            var result = _service.GetType().GetMethod("GetWorkPattern", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_service, new object[] { date }) as DefaultWorkPattern;

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Pattern1", result.Name);
        }
    }
}