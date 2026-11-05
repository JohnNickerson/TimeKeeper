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
        var workPatternRepo = new MockRepository<Core.Model.DefaultWorkPattern>();
        var expectedHoursService = new ExpectedHoursService(new Maroon.Repositories.SingleShardRepository<Core.Model.Holiday>(holidaysMapper), workPatternRepo);

        Core.Model.DefaultWorkPattern item = new(DateTime.Today, null, "Test Work Pattern", 8, false);
        workPatternRepo.Create(item);

        // Act
        DateTime endDay = DateTime.Today.AddDays(7);
        expectedHoursService.UpdateWorkPattern(item.ID.ToString(), null, endDay, false, null, null, new bool[] { true, false, true, true, true, false, true });

        // Assert
        var workPattern = workPatternRepo.Find(item.ID);
        Assert.NotNull(workPattern);
        Assert.Equal("Test Work Pattern", workPattern.Name);
        Assert.Equal(endDay, workPattern.EndDate);
        var tuesday = Core.ExtensionMethods.GoForthTo(DateTime.Today, DayOfWeek.Tuesday);
        Assert.True(workPattern.DefaultWfh[DayOfWeek.Tuesday]);
    }

    // TODO: Test with file system abstraction. I think the CLI is not saving its results after updates.
}