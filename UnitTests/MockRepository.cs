using System;
using System.Collections.Generic;
using System.Text;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;

namespace UnitTests1
{
    class MockRepository<T> : IRepository<T> where T : AssimilationSoftware.Maroon.Model.ModelObject
    {
        private Dictionary<Guid, T> _items = new Dictionary<Guid, T>();

        public IEnumerable<T> Items => _items.Values;

        public void Create(T entity)
        {
            var idProperty = typeof(T).GetProperty("ID");
            if (idProperty == null) throw new InvalidOperationException("Entity type must have an ID property.");
            var id = (Guid)idProperty.GetValue(entity);
            if (_items.ContainsKey(id)) throw new ArgumentException("Entity with the same ID already exists.", nameof(entity));
            _items[id] = entity;
        }

        public void Delete(T entity)
        {
            var idProperty = typeof(T).GetProperty("ID");
            if (idProperty == null) throw new InvalidOperationException("Entity type must have an ID property.");
            var id = (Guid)idProperty.GetValue(entity);
            if (!_items.Remove(id)) throw new ArgumentException("Entity not found.", nameof(entity));
        }

        public T Find(Guid id)
        {
            return _items.TryGetValue(id, out var item) ? item : null;
        }

        public IEnumerable<T> FindAll()
        {
            return _items.Values;
        }

        public void SaveChanges()
        {
            // In a real repository, this would save changes to the database or data store.
        }

        public IEnumerable<List<T>> FindConflicts()
        {
            // Find all entries that share an ID and are not used as a previous revision for another entry, and group them together as conflicts
            var entryGroups = new Dictionary<Guid, List<T>>();
            foreach (var entry in _items.Values)
            {
                if (!entryGroups.ContainsKey(entry.ID))
                {
                    entryGroups[entry.ID] = new List<T>();
                }
                entryGroups[entry.ID].Add(entry);
            }
            // Remove entries that are used as a previous revision or merge revision for another entry
            var conflictGroups = new List<List<T>>();
            foreach (var group in entryGroups.Values)
            {
                var conflictGroup = new List<T>();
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

        public void Merge(T entity, Guid mergeId)
        {
            // Save a new revision of the entity with the same ID but updated LastModified timestamp, new revision ID, and the specified merge ID as the merge source
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            var newRevision = entity.Clone();
            newRevision.LastModified = DateTime.Now;
            newRevision.RevisionGuid = Guid.NewGuid();
            newRevision.MergeRevision = mergeId; 
            _items[newRevision.ID] = (T)newRevision;
        }

        public void SaveChanges(bool force = false)
        {
            // No operation
        }

        public IEnumerable<Guid> FindObsoleteRevisionIds()
        {
            // List all revisions where there's a newer revision with the same ID
            var latestRevisions = new Dictionary<Guid, T>();
            foreach (var entry in _items.Values)
            {
                if (!latestRevisions.ContainsKey(entry.ID) || latestRevisions[entry.ID].LastModified < entry.LastModified)
                {
                    latestRevisions[entry.ID] = entry;
                }
            }
            var obsoleteIds = new List<Guid>();
            foreach (var entry in _items.Values)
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
                _items.Remove(id);
            }
            return obsoleteIds.Count();
        }

        public void Update(T entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (!_items.ContainsKey(entity.ID)) throw new ArgumentException("Entity not found.", nameof(entity));
            _items[entity.ID] = entity;

        }
    }
}
