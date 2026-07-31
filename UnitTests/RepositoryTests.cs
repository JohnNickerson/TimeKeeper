using System.IO.Abstractions.TestingHelpers;
using AssimilationSoftware.Maroon.DataSources.Text;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
using UnitTests1;
using Xunit;

namespace AssimilationSoftware.TimeKeeper.UnitTests;

public class RepositoryTests
{
    public RepositoryTests()
    {
    }

    [Fact]
    public void Find()
    {
        var _repository = new OriginShardRepository<TimeLogEntry>(new TimeLogCsvSource(Path.Combine(".", $"time-{Environment.MachineName}.csv"), new MockFileSystem()));
        _repository.FindObsoleteRevisionIds().Count();
    }
}