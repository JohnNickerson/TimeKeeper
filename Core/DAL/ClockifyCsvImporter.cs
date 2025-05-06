using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using System.IO.Abstractions;
using System.Diagnostics.Contracts;
using AssimilationSoftware.TimeKeeper.Core.Extensions;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class ClockifyCsvImporter : IDataImporter
    {
        /// <summary>
        /// The file name on which this mapper will operate.
        /// </summary>
        public string FileName;

        private readonly IFileSystem fileSystem;

        /// <summary>
        /// Constructs a new time log entry disk mapper.
        /// </summary>
        /// <param name="filename">The file this mapper will work on.</param>
        public ClockifyCsvImporter(string filename)
        {
            FileName = filename;
            fileSystem = new FileSystem();
        }

        public ClockifyCsvImporter(string filename, IFileSystem fileSystem)
        {
            FileName = filename;
            this.fileSystem = fileSystem ?? new FileSystem();
        }

        public IEnumerable<TimeLogEntry> LoadAll()
        {
            var log = new List<TimeLogEntry>();
            if (fileSystem.File.Exists(FileName))
            {
                Debug.WriteLine("Loading Clockify CSV file: " + FileName);
                foreach (var line in fileSystem.File.ReadAllLines(FileName).Skip(1))
                {
                    var tokens = line.Tokenise();
                    if (Validate(tokens))
                    {
                        // Parse out the details.
                        // "Project","Client","Description","Task","User","Group","Email","Tags","Billable","Start Date","Start Time","End Date","End Time","Duration (h)","Duration (decimal)","Billable Rate (USD)","Billable Amount (USD)"
                        var t = new TimeLogEntry
                        {
                            Project = tokens[0],
                            Client = tokens[1],
                            Note = string.IsNullOrWhiteSpace(tokens[3]) ? tokens[2] : tokens[3],
                            // WFH = tokens[7].ToLower().Equals("wfh"),
                            // NOTE: WFH status is stored in the day, not in the entry.
                            Billable = tokens[5].ToLower().Equals("yes"),

                            StartTime = DateTime.Parse(tokens[9] + " " + tokens[10]),
                            EndTime = DateTime.Parse(tokens[11] + " " + tokens[12]),
                            ID = Guid.NewGuid(),
                            ImportHash = line.CalculateHash(),

                            PrevRevision = null,
                            LastModified = DateTime.Now,
                            IsDeleted = false,
                            RevisionGuid = Guid.NewGuid(),
                        };
                        // Add the entry object to the log.
                        log.Add(t);
                    }
                    else
                    {
                        Trace.WriteLine("Clockify parse error: " + line);
                    }
                }
            }
            return log;
        }


        public bool Validate(IEnumerable<string> tokens)
        {
            return DateTime.TryParse(tokens.ElementAt(9), out _);
        }
    }
}