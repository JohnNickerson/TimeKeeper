using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace UnitTests1
{
    internal class MockWorkPatternMapper : IDataSource<DefaultWorkPattern>
    {
        private Dictionary<Guid, DefaultWorkPattern> _workPatterns = new Dictionary<Guid, DefaultWorkPattern>();

        public MockWorkPatternMapper()
        {
        }

        public void Delete(DefaultWorkPattern item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (!_workPatterns.Remove(item.ID)) throw new ArgumentException("Item not found.", nameof(item));
        }

        public IEnumerable<DefaultWorkPattern> FindAll()
        {
            foreach (var item in _workPatterns.Values)
            {
                yield return item;
            }
        }

        public DefaultWorkPattern? FindRevision(Guid id)
        {
            if (_workPatterns.TryGetValue(id, out var item))
            {
                return item;
            }
            return null;
        }

        public DateTime GetLastWriteTime()
        {
            return _workPatterns.Values.Max(wp => wp.LastModified);
        }

        public DefaultWorkPattern Insert(DefaultWorkPattern item)
        {
            _workPatterns[item.ID] = item;
            return item;
        }

        public DefaultWorkPattern Load(Guid id)
        {
            if (_workPatterns.TryGetValue(id, out var item))
            {
                return item;
            }
            throw new KeyNotFoundException($"Item with ID {id} not found.");
        }

        public IEnumerable<DefaultWorkPattern> LoadAll()
        {
            return _workPatterns.Values;
        }

        public void Purge(params Guid[] ids)
        {
            _workPatterns = _workPatterns.Where(kvp => !ids.Contains(kvp.Key)).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        public void Save(DefaultWorkPattern item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (_workPatterns.ContainsKey(item.ID)) throw new ArgumentException("Item with the same ID already exists.", nameof(item));
            _workPatterns[item.ID] = item;
        }

        public void SaveAll(IEnumerable<DefaultWorkPattern> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            foreach (var item in items)
            {
                Save(item);
            }
        }
    }
}
