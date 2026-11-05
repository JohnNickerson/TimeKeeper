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

        public IEnumerable<List<TimeLogEntry>> FindConflicts()
        {
            // Find all entries that share an ID and are not used as a previous revision for another entry, and group them together as conflicts
            var entryGroups = new Dictionary<Guid, List<TimeLogEntry>>();
            foreach (var entry in _timeLogEntries.Values)
            {
                if (!entryGroups.ContainsKey(entry.ID))
                {
                    entryGroups[entry.ID] = new List<TimeLogEntry>();
                }
                entryGroups[entry.ID].Add(entry);
            }
            // Remove entries that are used as a previous revision or merge revision for another entry
            var conflictGroups = new List<List<TimeLogEntry>>();
            foreach (var group in entryGroups.Values)
            {
                var conflictGroup = new List<TimeLogEntry>();
                foreach (var entry in group)
                {
                    if (!group.Any(e => e.RevisionGuid == entry.ID || e.MergeRevision == entry.ID))
                    {
                        conflictGroup.Add(entry);
                    }
                }
                if (conflictGroup.Count > 1)
                {
                    conflictGroups.Add(conflictGroup);
                }
            }
            return conflictGroups;
        }

        public void Merge(TimeLogEntry entity, Guid mergeId)
        {
            // Save a new revision of the entity with the same ID but updated LastModified timestamp, new revision ID, and the specified merge ID as the merge source
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            var newRevision = new TimeLogEntry
            {
                ID = entity.ID,
                Client = entity.Client,
                Project = entity.Project,
                Note = entity.Note,
                StartTime = entity.StartTime,
                EndTime = entity.EndTime,
                LastModified = DateTime.UtcNow,
                RevisionGuid = Guid.NewGuid(),
                MergeRevision = mergeId
            };
            _timeLogEntries[newRevision.ID] = newRevision;
        }

        public void SaveChanges(bool force = false)
        {
            // No operation
        }

        public IEnumerable<Guid> FindObsoleteRevisionIds()
        {
            // List all revisions where there's a newer revision with the same ID
            var latestRevisions = new Dictionary<Guid, TimeLogEntry>();
            foreach (var entry in _timeLogEntries.Values)
            {
                if (!latestRevisions.ContainsKey(entry.ID) || latestRevisions[entry.ID].LastModified < entry.LastModified)
                {
                    latestRevisions[entry.ID] = entry;
                }
            }
            var obsoleteIds = new List<Guid>();
            foreach (var entry in _timeLogEntries.Values)
            {
                if (latestRevisions.TryGetValue(entry.ID, out var latest) && latest.LastModified > entry.LastModified)
                {
                    obsoleteIds.Add(entry.ID);
                }
            }
            return obsoleteIds;
        }

        public int Compress()
        {
            // Remove all obsolete revisions and return the number of entries removed
            var obsoleteIds = FindObsoleteRevisionIds();
            foreach (var id in obsoleteIds)
            {
                _timeLogEntries.Remove(id);
            }
            return obsoleteIds.Count();
        }

        public IEnumerable<TimeLogEntry> Items { get { return _timeLogEntries.Values; } }
    }
}
