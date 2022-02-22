using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class HolidaysCsvMapper : IMapper<Holiday>
    {
        private readonly string _filename;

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
                File.AppendAllLines(_filename, new[] { "Date,Name,ID,Hours,WFH" });
            }
        }

        public IEnumerable<Holiday> LoadAll()
        {
            if (!File.Exists(_filename)) return new List<Holiday>();
            var skip1 = true;
            var result = new List<Holiday>();
            foreach (var lin in File.ReadAllLines(_filename))
            {
                if (skip1)
                {
                    skip1 = false;
                }
                else
                {
                    var bits = lin.Split(',');
                    result.Add(new Holiday
                    {
                        Date = DateTime.Parse(bits[0]),
                        Title = bits[1],
                        ID = new Guid(bits[2]),
                        WorkHours = bits.Length >= 4 ? decimal.Parse(bits[3]) : 0,
                        WorkedFromHome = bits.Length >= 5 && bool.Parse(bits[4])
                    });
                }
            }
            return result;
        }

        public void Delete(string iD)
        {
            var allhols = LoadAll().Where(h => !h.ID.ToString().ToLower().StartsWith(iD));
            SaveAll(allhols.ToList());
        }

        public void Delete(Holiday hol)
        {
            var allhols = LoadAll().Where(h => h.ID != hol.ID);
            SaveAll(allhols.ToList());
        }

        public void SaveAll(IEnumerable<Holiday> allhols)
        {
            var contents = new StringBuilder();
            contents.AppendLine("Date,Name,ID,Hours,WFH");
            foreach (var h in allhols)
            {
                contents.AppendLine(string.Join(",", h.ToCsv()));
            }
            File.WriteAllText(_filename, contents.ToString());
        }

        public Holiday Load(Guid id)
        {
            return LoadAll().FirstOrDefault(h => h.ID == id);
        }
    }
}
