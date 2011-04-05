using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace AssimilationSoftware.TimeKeeper
{
    class TimeLogEntry
    {
        /// <summary>
        /// The start date and time of the entry.
        /// </summary>
        public DateTime StartTime;

        /// <summary>
        /// The end date and time of the entry.
        /// </summary>
        public DateTime EndTime;

        /// <summary>
        /// The ticket code to which this time is to be charged.
        /// </summary>
        public string Ticket;

        /// <summary>
        /// The client for whom the work was done.
        /// </summary>
        public string Client;

        /// <summary>
        /// A flag indicating whether the client is to pay for the work.
        /// </summary>
        public bool Billable;

        /// <summary>
        /// A short description of the time interval.
        /// </summary>
        public string Note;

        public static List<TimeLogEntry> Deserialise(string filename)
        {
            List<TimeLogEntry> log = new List<TimeLogEntry>();
            foreach (string line in File.ReadAllLines(filename))
            {
                string[] tokens = line.Split(',');
                DateTime startdate;
                // If the start date is less than two weeks ago
                if (DateTime.TryParse(tokens[0], out startdate))
                {
                    // Parse out the details.
                    TimeLogEntry t = new TimeLogEntry();
                    t.StartTime = DateTime.Parse(string.Format("{0} {1}", tokens[0], tokens[1]));
                    t.EndTime = DateTime.Parse(string.Format("{0} {1}", tokens[2], tokens[3]));
                    t.Client = tokens[4].Replace("\"", "");
                    t.Ticket = tokens[5].Replace("\"", "");
                    t.Note = tokens[6].Replace("\"", "");
                    t.Billable = tokens[7].ToLower().Equals("true");
                    // Add the entry object to the log.
                    log.Add(t);
                }
            }
            return log;
        }

        /// <summary>
        /// Gets the difference between start and end time for the entry.
        /// </summary>
        public TimeSpan Duration
        {
            get
            {
                return EndTime - StartTime;
            }
        }

        /// <summary>
        /// Gets the number of the week in which the work took place.
        /// </summary>
        public int WeekNumber
        {
            get
            {
                return StartTime.DayOfYear / 7;
            }
        }

        /// <summary>
        /// Gets the duration rounded off to the nearest quarter hour.
        /// </summary>
        public double RoundedDuration
        {
            get
            {
                return Math.Round(Duration.TotalMinutes * 4.0) / 4.0;
            }
        }
    }
}
