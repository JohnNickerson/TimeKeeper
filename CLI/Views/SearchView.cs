using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace AssimilationSoftware.TimeKeeper.CLI.Views
{
    public class SearchView
    {
        public ViewModel Model { get; internal set; }
        public ISearchSpecification<TimeLogEntry> Search { get; internal set; }

        internal void Run(bool verbose = false)
        {
            Model.Refresh();
            Model.SearchSpecification = Search;

            var display = new Table();
            if (verbose)
            {
                display.AddColumn(new TableColumn("ID"));
            }
            display.AddColumns(
                    new TableColumn("Date"),
                    new TableColumn("Client"),
                    new TableColumn("Project"),
                    new TableColumn("Description"),
                    new TableColumn("Time").RightAligned()
);
            var sortedResults = Model.SearchResults.OrderBy(t => t.StartTime);
            foreach (var e in sortedResults)
            {
                var row = new List<IRenderable>();
                if (verbose)
                {
                    row.Add(new Markup(e.ID.ToString()));
                }
                row.AddRange(new List<IRenderable>
                {
                    new Markup(e.StartTime.ToString("dd/MM/yyyy")),
                    new Markup(EscapeMarkup(e.Client)),
                    new Markup(EscapeMarkup(e.Project)),
                    new Markup(EscapeMarkup(e.Note)),
                    new Markup(FormatLongTime(e.Duration()))
                });
                display.AddRow(row);
            }
            display.AddEmptyRow();
            var totalRow = new List<IRenderable>{
                    new Markup("Total"),
                    new Markup(string.Empty),
                    new Markup(string.Empty),
                    new Markup(string.Empty),
                    new Markup(FormatLongTime(new TimeSpan(Model.SearchResults.Sum(t => t.Duration().Ticks))))
            };
            if (verbose)
            {
                totalRow.Insert(1, new Markup(string.Empty));
            }
            display.Rows.Add(totalRow);
            AnsiConsole.Write(display);
            Console.WriteLine();
        }

        /// <summary>
        /// Escapes square brackets in a string for display in the console.
        /// </summary>
        /// <param name="text">The text to escape.</param>
        /// <returns>The escaped text.</returns>
        private string EscapeMarkup(string text)
        {
            return text.Replace("[", "[[").Replace("]", "]]");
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
