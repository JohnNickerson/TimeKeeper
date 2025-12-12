using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Search;
using AssimilationSoftware.TimeKeeper.Core.Model;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace AssimilationSoftware.TimeKeeper.CLI.Views
{
    public class QuarterlyView
    {
        public ViewModel VM { get; set; }
        public int Year { get; set; }
        public int Quarter { get; set; }

        public void Run()
        {
            // Set the ViewModel search range.
            Quarter = Quarter == 0 ? (DateTime.Now.Month - 1) / 3 + 1 : Quarter;
            var startmonth = (Quarter - 1) * 3 + 1;
            var startdate = new DateTime(Year == 0 ? DateTime.Now.Year : Year, startmonth, 1);
            var enddate = startdate.AddMonths(3).AddDays(-1);
            VM.Refresh();
            var SearchStartDate = startdate;
            var SearchEndDate = enddate;
            VM.SearchSpecification = new MinDateSpecification(SearchStartDate).And(new MaxDateSpecification(SearchEndDate));

            // Pivot the data by month.
            var quarterdata = VM.SearchResults.GroupBy(c => new { c.Project, c.StartTime.Month }).Select(g => new { g.Key.Project, g.Key.Month, Duration = g.Sum(a => a.Duration().Ticks) });

            // Display it.
            if (quarterdata.Count() > 0)
            {
                var tab = new Table().LeftAligned();
                tab.AddColumn("Project");
                // Header row.
                foreach (var v in (from i in quarterdata select i.Month).Distinct().OrderBy(i => i))
                {
                    tab.AddColumn(new TableColumn(string.Format("{0:MMM}", new DateTime(DateTime.Now.Year, v, 1))).RightAligned());
                }
                tab.AddColumn(new TableColumn("Total").RightAligned());

                // Table data.
                foreach (var project in quarterdata.Select(v => v.Project).OrderBy(v => v).Distinct())
                {
                    var row = new List<IRenderable>();
                    row.Add(new Markup(project.EscapeMarkup()));
                    foreach (var v in quarterdata.Select(k => k.Month).Distinct())
                    {
                        var d = quarterdata.Where(k => k.Project == project && k.Month == v).Select(k => k.Duration);
                        row.Add(new Markup(FormatLongTime(new TimeSpan(d.Sum()))));
                    }
                    row.Add(new Markup(FormatLongTime(new TimeSpan(quarterdata.Where(k => k.Project == project).Select(k => k.Duration).Sum()))));
                    tab.Rows.Add(row);
                }

                // Total row.
                tab.AddEmptyRow();
                var totalrow = new List<IRenderable>();
                totalrow.Add(new Markup("Total"));
                foreach (var v in (from i in quarterdata select i.Month).Distinct().OrderBy(i => i))
                {
                    totalrow.Add(new Markup(FormatLongTime(new TimeSpan(quarterdata.Where(k => k.Month == v).Select(k => k.Duration).Sum()))));
                }
                totalrow.Add(new Markup(FormatLongTime(new TimeSpan(quarterdata.Select(k => k.Duration).Sum()))));
                tab.Rows.Add(totalrow);
                AnsiConsole.Write(tab);
                Console.WriteLine();
            }
            else
            {
                Console.WriteLine("No data to summarise.");
            }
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
        static string FormatLongTime(TimeSpan time, bool fraction = false)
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
                if (fraction)
                    result.AppendFormat("{0:0.00}", abs.TotalHours);
                else
                    result.AppendFormat("{0:0}:{1:00}", abs.Hours + 24 * abs.Days, abs.Minutes);
            }
            return result.ToString();
        }
    }
}
