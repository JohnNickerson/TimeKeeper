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

        public IEnumerable<Holiday> LoadAll()
        {
            if (!File.Exists(_filename)) yield break;
            var skip1 = true;
            foreach (var lin in File.ReadAllLines(_filename))
            {
                if (skip1)
                {
                    skip1 = false;
                    continue;
                }
                else
                {
                    var bits = lin.Split(',');
                    yield return new Holiday
                    {
                        Date = DateTime.Parse(bits[0]),
                        Title = bits[1],
                        ID = new Guid(bits[2])
                    };
                }
            }
        }

        public void Delete(string iD)
        {
            var allhols = LoadAll().Where(h => !h.ID.ToString().ToLower().StartsWith(iD));
            SaveAll(allhols);
        }

        private void SaveAll(IEnumerable<Holiday> allhols)
        {
            StringBuilder contents = new StringBuilder();
            contents.AppendLine("Date,Name,ID");
            foreach (var h in allhols)
            {
                contents.AppendLine(string.Join(",", h.ToCsv()));
            }
            File.WriteAllText(_filename, contents.ToString());
        }
    }
}
