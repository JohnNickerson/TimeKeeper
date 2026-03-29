using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class WorkPatternCsvMapper : IDataSource<DefaultWorkPattern>
    {
        private readonly string _filename;
        private const string csvHeader = "StartDate,EndDate,Name,SunHours,MonHours,TueHours,WedHours,ThuHours,FriHours,SatHours,SunWFH,MonWFH,TueWFH,WedWFH,ThuWFH,FriWFH,SatWFH,ID";

        public WorkPatternCsvMapper(string path, string fileName = "workPatterns.csv")
        {
            _filename = Environment.ExpandEnvironmentVariables(Path.Combine(path, fileName));
            EnsureFile();
        }

        public void Delete(DefaultWorkPattern item)
        {
            var patterns = FindAll().Where(p => p.ID != item.ID);
            SaveAll(patterns.ToList());
        }

        public void Purge(params Guid[] ids)
        {
            var idSet = ids.ToHashSet();
            var allPatterns = FindAll().Where(h => !idSet.Contains(h.ID));
            SaveAll(allPatterns.ToList());
        }

        public DefaultWorkPattern Load(Guid id)
        {
            return FindAll().FirstOrDefault(h => h.ID == id);
        }

        public IEnumerable<DefaultWorkPattern> FindAll()
        {
            if (!File.Exists(_filename)) yield break;
            var skip1 = true;
            var result = new List<DefaultWorkPattern>();
            foreach (var lin in File.ReadAllLines(_filename))
            {
                if (skip1)
                {
                    skip1 = false;
                }
                else if (DefaultWorkPattern.TryParse(lin, out var pattern))
                {
                    yield return pattern;
                }
                else
                {
                    Trace.WriteLine("WorkPattern parse error: " + lin);
                }
            }
            yield break;
        }

        public DefaultWorkPattern Insert(DefaultWorkPattern item)
        {
            EnsureFile();
            File.AppendAllLines(_filename, item.ToCsv());
            return item;
        }

        public void SaveAll(IEnumerable<DefaultWorkPattern> items)
        {
            var contents = new StringBuilder();
            contents.AppendLine(csvHeader);
            foreach (var h in items)
            {
                contents.AppendLine(string.Join(",", h.ToCsv()));
            }
            File.WriteAllText(_filename, contents.ToString());
        }

        private void EnsureFile()
        {
            if (!Directory.Exists(Path.GetDirectoryName(_filename)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filename));
            }
            if (!File.Exists(_filename))
            {
                File.AppendAllLines(_filename, new[] { csvHeader });
            }
        }

        public DefaultWorkPattern FindRevision(Guid id)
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
