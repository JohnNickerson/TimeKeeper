using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;

namespace UnitTests1
{
    class MockTimeLogMapper : IMapper<TimeLogEntry>
    {
        List<TimeLogEntry> _entries = new List<TimeLogEntry>();

        public void Delete(TimeLogEntry item)
        {
            if (_entries.Contains(item))
            {
                _entries.Remove(item);
            }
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
