using System;
using System.IO;
using AssimilationSoftware.TimeKeeper.Core.DAL;

namespace AssimilationSoftware.TimeKeeper.UnitTests;

public class CliPathNormalizationTests
{
    [Fact]
    public void HolidaysCsvMapper_Handles_FilePath_Input_By_Using_Parent_Directory()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var dataFilePath = Path.Combine(tempRoot, "holidays-JOHNLAPTOP2026.csv");
            var mapper = new HolidaysCsvMapper(dataFilePath, "holidays-JOHNLAPTOP2026.csv");
            var expectedPath = Path.Combine(tempRoot, "holidays-JOHNLAPTOP2026.csv");

            Assert.True(File.Exists(expectedPath));
            Assert.NotNull(mapper.FindAll());
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void WorkPatternCsvMapper_Handles_FilePath_Input_By_Using_Parent_Directory()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var dataFilePath = Path.Combine(tempRoot, "workPatterns-JOHNLAPTOP2026.csv");
            var mapper = new WorkPatternCsvMapper(dataFilePath, "workPatterns-JOHNLAPTOP2026.csv");
            var expectedPath = Path.Combine(tempRoot, "workPatterns-JOHNLAPTOP2026.csv");

            Assert.True(File.Exists(expectedPath));
            Assert.NotNull(mapper.FindAll());
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }
}
