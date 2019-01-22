using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AssimilationSoftware.TimeKeeper.CLI.Cuneiform
{
    public class Table
    {
        public Table()
        {
            Columns = new List<Column>();
            Rows = new List<Row>();
        }

        public List<Column> Columns { get; set; }
        public List<Row> Rows { get; set; }

        public bool AnyRowsNumbered
        {
            get { return Rows.Any(r => r.Numbered); }
        }

        public int ColumnIndex(Column column)
        {
            return Columns.IndexOf(column);
        }

        public int ColumnCalculatedWidth(Column column)
        {
            var coldex = ColumnIndex(column);
            return Math.Max((column.MaxWidth.HasValue
                        ? column.MaxWidth.Value
                        : Rows.Select(r => string.Format(column.FormatString, r.GetData(coldex))).Max(
                            s => s.Length)),column.Heading.Length);
        }

        public int RowIndex(Row row)
        {
            return Rows.IndexOf(row);
        }

        public string ToDisplayString()
        {
            var columnSpacer = "  ";
            var result = new StringBuilder();
            var numberColumn = new Column
                                   {
                                       Alignment = ColumnAlignment.Left,
                                       Format = "0",
                                       Heading = "",
                                       MaxWidth = Rows.Count.ToString().Length + 1
                                   };
            if (AnyRowsNumbered)
            {
                // Leave space for row numbers.
                result.Append(numberColumn.AlignString(numberColumn.Heading, numberColumn.MaxWidth.Value));
                result.Append(columnSpacer);
            }
            foreach (var c in Columns)
            {
                var maxwidth = ColumnCalculatedWidth(c);
                result.Append(c.AlignString(c.Heading, maxwidth));
                result.Append(columnSpacer); // Spacing between columns.
            }
            result.AppendLine();
            result.AppendLine();
            foreach (var row in Rows)
            {
                if (row.Numbered)
                {
                    result.Append(numberColumn.AlignString(RowIndex(row) + ".", numberColumn.MaxWidth.Value));
                    result.Append(columnSpacer);
                }
                else if (AnyRowsNumbered)
                {
                    result.Append(' ', Rows.Count.ToString().Length + 1 + columnSpacer.Length);
                }
                foreach (var c in Columns)
                {
                    var maxwidth = ColumnCalculatedWidth(c);
                    var val = string.Format(c.FormatString, row.GetData(ColumnIndex(c)));
                    result.Append(c.AlignString(val, maxwidth));
                    result.Append(columnSpacer);
                }
                result.AppendLine();
            }

            return result.ToString();
        }
    }
}
