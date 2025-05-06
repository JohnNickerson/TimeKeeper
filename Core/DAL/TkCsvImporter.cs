using System;
using System.Collections.Generic;
using System.IO;
using AssimilationSoftware.Maroon.Mappers.Csv;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class TkCsvImporter : IDataImporter
    {
        /// <summary>
        /// The file name on which this mapper will operate.
        /// </summary>
        public string FileName;

        /// <summary>
        /// Constructs a new time log entry disk mapper.
        /// </summary>
        /// <param name="filename">The file this mapper will work on.</param>
        public TkCsvImporter(string filename)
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
                    if (DateTime.TryParse(tokens[0], out _))
                    {
                        // Parse out the details.
                        var t = new TimeLogEntry
                        {
                            StartTime = DateTime.Parse(tokens[0]),
                            EndTime = DateTime.Parse(tokens[1]),
                            Client = tokens[2].Replace("\"", ""),
                            Project = tokens[3].Replace("\"", ""),
                            Note = tokens[4].Replace("\"", ""),
                            Billable = tokens[5].ToLower().Equals("true"),
                            //WorkedFromHome = tokens[6].ToLower.Equals("true"),
                            ID = Guid.NewGuid(),
                            //RevisionGuid = tokens.Length > 6 ? Guid.TryParse(tokens[6], out RevisionGuid) : Guid.NewGuid(),
                            ImportHash = line.CalculateHash(),

                            PrevRevision = null,
                            LastModified = DateTime.Now,
                            IsDeleted = false,
                        };
                        if (tokens.Length > 6 && Guid.TryParse(tokens[6], out var revGuid))
                        {
                            t.RevisionGuid = revGuid;
                        }
                        else
                        {
                            t.RevisionGuid = Guid.NewGuid();
                        }
                        // Add the entry object to the log.
                        log.Add(t);
                    }
                }
            }
            return log;
        }
    }
}
