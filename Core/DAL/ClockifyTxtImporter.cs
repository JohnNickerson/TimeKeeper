using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;

namespace AssimilationSoftware.TimeKeeper.Core.DAL;

public class ClockifyTxtImporter : IDataImporter
{
    public string FileName { get; set; }

    private readonly IFileSystem fileSystem;

    public ClockifyTxtImporter(string fileName)
    {
        FileName = fileName;
        fileSystem = new FileSystem();
    }

    public ClockifyTxtImporter(string fileName, IFileSystem fileSystem)
    {
        FileName = fileName;
        this.fileSystem = fileSystem ?? new FileSystem();
    }

    public IEnumerable<TimeLogEntry> LoadAll()
    {
        var fileContent = fileSystem.File.ReadAllText(FileName);
        if (!Validate(fileContent))
        {
            throw new InvalidOperationException("The provided file does not appear to be a valid Clockify Txt export.");
        }
        var lines = Extract(fileContent);
        var logEntries = new List<TimeLogEntry>();
        // Process the lines in groups of 5 (date/description/duration/start-end/user)
        for (int i = 0; i < lines.Count(); i += 5)
        {
            var dateLine = lines.ElementAt(i);
            var descriptionLine = lines.ElementAt(i + 1).Split(" - ").Select(s => s.Trim());
            var durationLine = lines.ElementAt(i + 2);
            var timeLine = lines.ElementAt(i + 3).Split('-').Select(s => s.Trim());
            var userLine = lines.ElementAt(i + 4);

            string dateString = dateLine.Substring(0, 10);
            var date = DateTime.Parse(dateString);
            var description = dateLine.Substring(11).Trim();
            var client = descriptionLine.ElementAtOrDefault(0) ?? "";
            var project = descriptionLine.ElementAtOrDefault(1) ?? "";
            var taskOrTags = descriptionLine.ElementAtOrDefault(2) ?? "";
            var tags = descriptionLine.ElementAtOrDefault(3) ?? "";
            var duration = TimeSpan.Parse(durationLine); // We don't actually use this.
            var startTime = DateTime.Parse(dateString + " " + timeLine.ElementAtOrDefault(0));
            var endTime = DateTime.Parse(dateString + " " + timeLine.ElementAtOrDefault(1));
            var user = userLine.Trim();

            logEntries.Add(new TimeLogEntry
            {
                Project = project,
                Client = client,
                Note = string.IsNullOrWhiteSpace(tags) ? description : taskOrTags,
                StartTime = startTime,
                EndTime = endTime,
                Billable = false, // The Txt export doesn't include billable status, so we'll default to false.
                ID = Guid.NewGuid(),
                RevisionGuid = Guid.NewGuid(),
                PrevRevision = null,
                LastModified = DateTime.Now,
                IsDeleted = false
            });
        }
        return logEntries;
    }

    public bool Validate(string txtLines)
    {
        IEnumerable<string> lines = Extract(txtLines);
        return lines.Count() % 5 == 0;
    }

    private static IEnumerable<string> Extract(string txtLine)
    {
        return txtLine.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries).Skip(4)
            .Where(l => !l.Contains("Created with Clockify"));
    }
}