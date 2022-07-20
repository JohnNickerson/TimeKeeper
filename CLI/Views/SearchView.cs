using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AssimilationSoftware.Cuneiform;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;

namespace AssimilationSoftware.TimeKeeper.CLI.Views
{
    public class SearchView
    {
        public ViewModel Model { get; internal set; }
        public ISearchSpecification<TimeLogEntry> Search { get; internal set; }

        internal void Run()
        {
            Model.Refresh();
            Model.SearchSpecification = Search;

            var display = new Table
            {
                Columns = new List<Column>
                {
                    new Column { Heading = "Date", Format = "dd/MM/yyyy", MinWidth = 10 },
                    new Column { Heading = "Client" },
                    new Column { Heading = "Project" },
                    new Column { Heading   ="Description" },
                    new Column { Heading = "Time", Alignment = ColumnAlignment.Right }
                }
            };
            var sortedResults = Model.SearchResults.OrderBy(t => t.StartTime);
            foreach (var e in sortedResults)
            {
                display.Rows.Add(new Row
                {
                    Data = new List<object>
                {
                    e.StartTime,
                    e.Client,
                    e.Project,
                    e.Note,
                    FormatLongTime(e.Duration())
                }
                });
            }
            display.Rows.Add(new Row());
            display.Rows.Add(new Row
            {
                Data = new List<object>
                {
                    "Total",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    FormatLongTime(new TimeSpan(Model.SearchResults.Sum(t => t.Duration().Ticks)))
                }
            });
            display.MaxWidth = Console.WindowWidth - 3;
            Console.WriteLine(display.ToDisplayString());
        }
        /// <summary>
        /// Formats a timespan value for printing, with an option to pad it out with spaces as required.
        /// </summary>
        /// <param name="time">The timespan value to format.</param>
        /// <param name="pad">True to pad out the hours value to two spaces if required, false to use just one character when hours are less than 10.</param>
        /// <returns>
        /// For a zero timespan: -
        /// When "pad" is false: h:mm (hours greater than 10 will be shown with two digits)
        /// When "pad" is true: hh:mm (first "h" will be a space if hours are less than 10)
        /// </returns>
        static string FormatLongTime(TimeSpan time)
        {
            var result = new StringBuilder();
            if (time.Ticks == 0)
                result.Append("-");
            else
            {
                if (time.Ticks < 0)
                {
                    result.Append("-");
                }
                else if (time.TotalHours < 10 && time.TotalHours > 0)
                {
                    result.Append(" ");
                }
                var abs = time.Duration();
                result.AppendFormat("{0:0}:{1:00}", abs.Hours + 24 * abs.Days, abs.Minutes);
            }
            return result.ToString();
        }
    }
}
