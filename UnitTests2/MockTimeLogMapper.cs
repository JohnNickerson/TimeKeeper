using AssimilationSoftware.PimData.Interfaces;
using AssimilationSoftware.PimData.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace UnitTests
{
    class MockTimeLogMapper : IPimDataMapper<TimeLogEntry>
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
            else
            {
                return null;
            }
        }

        public List<TimeLogEntry> LoadAll()
        {
            return _entries;
        }

        public void Save(TimeLogEntry item)
        {
            _entries.Add(item);
        }

        public void SaveAll(List<TimeLogEntry> items)
        {
            throw new NotImplementedException();
        }
    }
}
