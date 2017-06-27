using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AssimilationSoftware.Cuneiform
{
    public class Row
    {
        public Row()
        {
            Data = new List<object>();
        }

        public Row(params object[] dat) : this()
        {
            Data.AddRange(dat);
        }

        public bool Numbered { get; set; }
        public List<object> Data { get; set; }

        internal object GetData(int p)
        {
            return Data.Count > p ? Data[p] : "";
        }
    }
}
