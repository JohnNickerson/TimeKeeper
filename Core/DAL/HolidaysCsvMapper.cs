using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class HolidaysCsvMapper : IDataSource<Holiday>
    {
        private readonly string _filename;
        private readonly IFileSystem _fileSystem;
        private static readonly string csvHeader = "Date,Name,ID,Hours,WFH,RevisionID,PrevRevisionID,MergeRevisionID";

        public HolidaysCsvMapper(string path, string fileName, IFileSystem fileSystem = null)
        {
            _fileSystem = fileSystem ?? new FileSystem();
            _filename = _fileSystem.Path.Combine(NormalizePath(path), fileName);
            EnsureFile();
        }

        public HolidaysCsvMapper(string filePath, IFileSystem fileSystem = null)
        {
            _fileSystem = fileSystem ?? new FileSystem();
            _filename = Environment.ExpandEnvironmentVariables(filePath);
            EnsureFile();
        }

        private string NormalizePath(string path)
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

            if (_fileSystem.File.Exists(path) && !_fileSystem.Directory.Exists(path))
            {
                return _fileSystem.Path.GetDirectoryName(path) ?? path;
            }

            var ext = _fileSystem.Path.GetExtension(path);
            if (!string.IsNullOrWhiteSpace(ext) && string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
            {
                return _fileSystem.Path.GetDirectoryName(path) ?? path;
            }

            return path;
        }

        public Holiday Insert(Holiday item)
        {
            EnsureFile();
            _fileSystem.File.AppendAllLines(_filename, item.ToCsv());
            return item;
        }

        private void EnsureFile()
        {
            var dir = _fileSystem.Path.GetDirectoryName(_filename);
            if (string.IsNullOrWhiteSpace(dir))
            {
                throw new InvalidOperationException($"Invalid file path: {_filename}");
            }

            if (_fileSystem.File.Exists(dir) && !_fileSystem.Directory.Exists(dir))
            {
                dir = _fileSystem.Path.GetDirectoryName(dir) ?? throw new InvalidOperationException($"Invalid directory path for file: {_filename}");
            }

            if (!_fileSystem.Directory.Exists(dir))
            {
                _fileSystem.Directory.CreateDirectory(dir);
            }
            if (!_fileSystem.File.Exists(_filename))
            {
                _fileSystem.File.AppendAllLines(_filename, [csvHeader]);
            }
        }

        public IEnumerable<Holiday> FindAll()
        {
            if (!_fileSystem.File.Exists(_filename)) yield break;
            var skip1 = true;
            foreach (var lin in _fileSystem.File.ReadAllLines(_filename))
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
                        WorkedFromHome = bits.Length >= 5 && bool.Parse(bits[4]),
                        RevisionGuid = Guid.Parse(bits[5]),
                        PrevRevision = string.IsNullOrEmpty(bits[6]) ? null : Guid.Parse(bits[6]),
                        MergeRevision = string.IsNullOrEmpty(bits[7]) ? null : Guid.Parse(bits[7])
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
            contents.AppendLine(csvHeader);
            foreach (var h in allHols)
            {
                contents.AppendLine(string.Join(",", h.ToCsv()));
            }
            _fileSystem.File.WriteAllText(_filename, contents.ToString());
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
            if (_fileSystem.File.Exists(_filename))
            {
                return _fileSystem.File.GetLastWriteTimeUtc(_filename);
            }
            return DateTime.MinValue;
        }
    }
}
