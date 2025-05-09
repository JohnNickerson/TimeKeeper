using System;
using System.Collections.Generic;
using System.Text;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;

namespace UnitTests1
{
    class MockTimeLogRepository : IRepository<TimeLogEntry>
    {
private Dictionary<Guid, TimeLogEntry> _timeLogEntries = new Dictionary<Guid, TimeLogEntry>();

        public TimeLogEntry Find(Guid id)
        {
            return _timeLogEntries.TryGetValue(id, out var entry) ? entry : null;
        }

        public IEnumerable<TimeLogEntry> FindAll()
        {
            return _timeLogEntries.Values;
        }

        public void Create(TimeLogEntry entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (_timeLogEntries.ContainsKey(entity.ID)) throw new ArgumentException("Entity with the same ID already exists.", nameof(entity));
            _timeLogEntries[entity.ID] = entity;
        }

        public void Delete(TimeLogEntry entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (!_timeLogEntries.Remove(entity.ID)) throw new ArgumentException("Entity not found.", nameof(entity));
        }

        public void Update(TimeLogEntry entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (!_timeLogEntries.ContainsKey(entity.ID)) throw new ArgumentException("Entity not found.", nameof(entity));
            _timeLogEntries[entity.ID] = entity;
        }

        public void SaveChanges()
        {
            // In a real repository, this would save changes to the database or data store.
        }

        public IEnumerable<TimeLogEntry> Items { get { return _timeLogEntries.Values; } }
    }
}
