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

    [Fact]
    public void TimeLogCsvSource_ReadsHeaderlessAndHeaderedAndRoundTripsMergeRevision()
    {
        var fileSystem = new MockFileSystem();
        var filePath = Path.Combine(".", $"time-{Environment.MachineName}.csv");
        var entityId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var revisionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var mergeRevisionId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        fileSystem.Directory.CreateDirectory(".");
        fileSystem.File.WriteAllText(
            filePath,
            "2026-01-02 09:00:00,2026-01-02 10:30:00,Contoso,Project 1,Legacy note,True,2026-01-02 10:30:00,False," +
            $"{entityId},{revisionId},");

        var source = new TimeLogCsvSource(filePath, fileSystem);
        var legacy = Assert.Single(source.FindAll());

        Assert.Equal(entityId, legacy.ID);
        Assert.Equal(revisionId, legacy.RevisionGuid);
        Assert.Equal("Contoso", legacy.Client);
        Assert.Equal("Project 1", legacy.Project);
        Assert.Equal("Legacy note", legacy.Note);
        Assert.True(legacy.Billable);
        Assert.Null(legacy.MergeRevision);

        var header =
            "StartTime,EndTime,Client,Project,Note,Billable,LastModified,IsDeleted,ID,RevisionGuid,PrevRevision,MergeRevision";
        fileSystem.File.WriteAllText(
            filePath,
            header + Environment.NewLine +
            $"2026-01-02 09:00:00,2026-01-02 10:30:00,Contoso,Project 1,Legacy note,True,2026-01-02 10:30:00,False,{entityId},{revisionId},,{mergeRevisionId}");

        var headerSource = new TimeLogCsvSource(filePath, fileSystem);
        var headered = Assert.Single(headerSource.FindAll());

        Assert.Equal(entityId, headered.ID);
        Assert.Equal(revisionId, headered.RevisionGuid);
        Assert.Equal(mergeRevisionId, headered.MergeRevision);

        var writtenPath = Path.Combine(".", "written-time.csv");
        fileSystem.File.WriteAllText(writtenPath, string.Empty);
        var writtenSource = new TimeLogCsvSource(writtenPath, fileSystem);
        var written = new TimeLogEntry
        {
            StartTime = new DateTime(2026, 1, 3, 9, 0, 0),
            EndTime = new DateTime(2026, 1, 3, 10, 30, 0),
            Client = "Contoso",
            Project = "Project 2",
            Note = "Round-trip note",
            Billable = true,
            LastModified = new DateTime(2026, 1, 3, 10, 30, 0),
            IsDeleted = false,
            ID = entityId,
            RevisionGuid = revisionId,
            PrevRevision = null,
            MergeRevision = mergeRevisionId
        };

        writtenSource.Insert(written);

        var roundTripped = Assert.Single(writtenSource.FindAll());
        Assert.Equal(written.ID, roundTripped.ID);
        Assert.Equal(written.RevisionGuid, roundTripped.RevisionGuid);
        Assert.Equal(written.MergeRevision, roundTripped.MergeRevision);
    }
}