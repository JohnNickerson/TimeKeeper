using Moq;
using UnitTests1;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.DAL;

namespace AssimilationSoftware.TimeKeeper.UnitTests;

public class WorkPatternTests
{
    [Fact]
    public void TestWorkPatternUpdate()
    {
        // Arrange
        Maroon.Interfaces.IDataSource<Core.Model.Holiday> holidaysMapper = new MockHolidaysMapper();
        Maroon.Interfaces.IDataSource<Core.Model.DefaultWorkPattern> workPatternMapper = new MockWorkPatternMapper();
        var expectedHoursService = new ExpectedHoursService(new Maroon.Repositories.SingleShardRepository<Core.Model.Holiday>(holidaysMapper), new Maroon.Repositories.SingleShardRepository<Core.Model.DefaultWorkPattern>(workPatternMapper));

        Core.Model.DefaultWorkPattern item = new(DateTime.Today, null, "Test Work Pattern", 8, false);
        workPatternMapper.Insert(item);

        // Act
        DateTime endDay = DateTime.Today.AddDays(7);
        expectedHoursService.UpdateWorkPattern(item.ID.ToString(), null, endDay, false, null, null, [true, false, true, true, true, false, true]);

        // Assert
        var workPattern = workPatternMapper.FindRevision(item.RevisionGuid);
        Assert.NotNull(workPattern);
        Assert.Equal("Test Work Pattern", workPattern.Name);
        Assert.Equal(endDay, workPattern.EndDate);
        var tuesday = Core.ExtensionMethods.GoForthTo(DateTime.Today, DayOfWeek.Tuesday);
        Assert.True(expectedHoursService.GetExpectedWfh(tuesday));
    }

    // TODO: Test with file system abstraction. I think the CLI is not saving its results after updates.
}