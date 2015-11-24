using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AssimilationSoftware.Cuneiform
{
    public class Column
    {
        public string Heading { get; set; }
        public string Format { get; set; }
        public int? MaxWidth { get; set; }
        public ColumnAlignment Alignment { get; set; }

        public string FormatString
        {
            get
            {
                if (string.IsNullOrEmpty(Format))
                {
                    return "{0}";
                }
                else
                {
                    return "{0:" + Format + "}";
                }
            }
        }

        public string AlignString(string value, int maxwidth)
        {
            switch (Alignment)
            {
                case ColumnAlignment.Left:
                    return value.PadRight(maxwidth).Substring(0, maxwidth);
                    break;
                case ColumnAlignment.Right:
                    return value.PadLeft(maxwidth).Substring(Math.Max(0, value.Length - maxwidth), maxwidth);
                    break;
                case ColumnAlignment.Centre:
                    // A tricky one.
                    while (value.Length < maxwidth)
                    {
                        value = string.Format(" {0} ", value);
                    }
                    return value.Substring(0, maxwidth);
                    break;
                default:
                    return value;
            }
        }
    }

    public enum ColumnAlignment
    {
        Left,
        Right,
        Centre
    }
}
