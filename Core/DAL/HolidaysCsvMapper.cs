using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class HolidaysCsvMapper : IDataSource<Holiday>
    {
        private readonly string _filename;
        public HolidaysCsvMapper(string path, string fileName = "holidays.csv")
        {
            _filename = Path.Combine(NormalizePath(path), fileName);
            EnsureFile();
        }

        private static string NormalizePath(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            path = Environment.ExpandEnvironmentVariables(path.Trim());
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path cannot be empty.", nameof(path));
            }

            if (File.Exists(path) && !Directory.Exists(path))
            {
                return Path.GetDirectoryName(path) ?? path;
            }

            var ext = Path.GetExtension(path);
            if (!string.IsNullOrWhiteSpace(ext) && string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetDirectoryName(path) ?? path;
            }

            return path;
        }

        public Holiday Insert(Holiday item)
        {
            EnsureFile();
            File.AppendAllLines(_filename, item.ToCsv());
            return item;
        }

        private void EnsureFile()
        {
            var dir = Path.GetDirectoryName(_filename);
            if (string.IsNullOrWhiteSpace(dir))
            {
                throw new InvalidOperationException($"Invalid file path: {_filename}");
            }

            if (File.Exists(dir) && !Directory.Exists(dir))
            {
                dir = Path.GetDirectoryName(dir) ?? throw new InvalidOperationException($"Invalid directory path for file: {_filename}");
            }

            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            if (!File.Exists(_filename))
            {
                File.AppendAllLines(_filename, new[] { "Date,Name,ID,Hours,WFH" });
            }
        }

        public IEnumerable<Holiday> FindAll()
        {
            if (!File.Exists(_filename)) yield break;
            var skip1 = true;
            foreach (var lin in File.ReadAllLines(_filename))
            {
                if (skip1)
                {
                    skip1 = false;
                }
                else
                {
                    var bits = lin.Split(',');
                    yield return new Holiday
                    {
                        Date = DateTime.Parse(bits[0]),
                        Title = bits[1],
                        ID = new Guid(bits[2]),
                        WorkHours = bits.Length >= 4 ? decimal.Parse(bits[3]) : 0,
                        WorkedFromHome = bits.Length >= 5 && bool.Parse(bits[4])
                    };
                }
            }
            yield break;
        }

        public void Delete(string iD)
        {
            var allHols = FindAll().Where(h => !h.ID.ToString().ToLower().StartsWith(iD));
            SaveAll(allHols.ToList());
        }

        public void Delete(Holiday hol)
        {
            var allHols = FindAll().Where(h => h.ID != hol.ID);
            SaveAll(allHols.ToList());
        }

        public void SaveAll(IEnumerable<Holiday> allHols)
        {
            var contents = new StringBuilder();
            contents.AppendLine("Date,Name,ID,Hours,WFH");
            foreach (var h in allHols)
            {
                contents.AppendLine(string.Join(",", h.ToCsv()));
            }
            File.WriteAllText(_filename, contents.ToString());
        }

        public void Purge(params Guid[] ids)
        {
            var idSet = ids.ToHashSet();
            var allHols = FindAll().Where(h => !idSet.Contains(h.ID));
            SaveAll(allHols.ToList());
        }

        public Holiday Load(Guid id)
        {
            return FindAll().FirstOrDefault(h => h.ID == id);
        }

        public Holiday FindRevision(Guid id)
        {
            return FindAll().FirstOrDefault(h => h.RevisionGuid == id);
        }

        public DateTime GetLastWriteTime()
        {
            if (File.Exists(_filename))
            {
                return File.GetLastWriteTimeUtc(_filename);
            }
            return DateTime.MinValue;
        }
    }
}
