using System;
using System.Collections.Generic;
using System.IO;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class CsvImporter
    {
        /// <summary>
        /// The file name on which this mapper will operate.
        /// </summary>
        public string FileName;

        /// <summary>
        /// Constructs a new time log entry disk mapper.
        /// </summary>
        /// <param name="filename">The file this mapper will work on.</param>
        public CsvImporter(string filename)
        {
            FileName = filename;
        }

        /// <summary>
        /// Reads a collection of time log entries from a file.
        /// </summary>
        /// <returns>A list of all time log entries in the file.</returns>
        public IEnumerable<TimeLogEntry> LoadAll()
        {
            var log = new List<TimeLogEntry>();
            if (File.Exists(FileName))
            {
                foreach (var line in File.ReadAllLines(FileName))
                {
                    var tokens = line.Split(',');
                    // If the start date is less than two weeks ago
                    if (DateTime.TryParse(tokens[0], out _))
                    {
                        // Parse out the details.
                        var t = new TimeLogEntry
                        {
                            StartTime = DateTime.Parse($"{tokens[0]} {tokens[1]}"),
                            EndTime = DateTime.Parse($"{tokens[2]} {tokens[3]}"),
                            Client = tokens[4].Replace("\"", ""),
                            Project = tokens[5].Replace("\"", ""),
                            Note = tokens[6].Replace("\"", ""),
                            Billable = tokens[7].ToLower().Equals("true"),
                            PrevRevision = null,
                            ID = Guid.NewGuid(),
                            LastModified = DateTime.Now,
                            IsDeleted = false,
                            RevisionGuid = Guid.NewGuid()
                        };
                        // Add the entry object to the log.
                        log.Add(t);
                    }
                }
            }
            return log;
        }
    }
}
