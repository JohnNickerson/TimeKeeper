using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class HolidaysCsvMapper
    {
        private string _filename;

        public HolidaysCsvMapper(string file)
        {
            _filename = file;
        }

        public void Save(Holiday item)
        {
            EnsureFile();
            File.AppendAllLines(_filename, item.ToCsv());
        }

        private void EnsureFile()
        {
            if (!File.Exists(_filename))
            {
                File.AppendAllLines(_filename, new string[] { "Date,Name,ID" });
            }
        }
    }
}
