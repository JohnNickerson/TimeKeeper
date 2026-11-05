using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;

namespace UnitTests1
{
    class MockTimeLogMapper : IDataSource<TimeLogEntry>
    {
        List<TimeLogEntry> _entries = new List<TimeLogEntry>();

        public void Delete(TimeLogEntry item)
        {
            if (_entries.Contains(item))
            {
                _entries.Remove(item);
            }
        }

        public IEnumerable<TimeLogEntry> FindAll()
        {
            return _entries;
        }

        public TimeLogEntry? FindRevision(Guid id)
        {
            return _entries.FirstOrDefault(e => e.RevisionGuid == id);
        }

        public DateTime GetLastWriteTime()
        {
            return _entries.Count > 0 ? _entries.Max(e => e.LastModified) : DateTime.MinValue;
        }

        public TimeLogEntry Insert(TimeLogEntry item)
        {
            _entries.Add(item);
            return item;
        }

        public TimeLogEntry Load(Guid id)
        {
            var search = from i in _entries where i.ID == id select i;
            if (search.Count() == 1)
            {
                return search.First();
            }

            return null;
        }

        public IEnumerable<TimeLogEntry> LoadAll()
        {
            return _entries;
        }

        public void Purge(params Guid[] ids)
        {
            _entries = _entries.Where(e => !ids.Contains(e.RevisionGuid)).ToList();
        }

        public void Save(TimeLogEntry item)
        {
            _entries.Add(item);
        }

        public void SaveAll(IEnumerable<TimeLogEntry> items)
        {
            _entries = items.ToList();
        }
    }
}
