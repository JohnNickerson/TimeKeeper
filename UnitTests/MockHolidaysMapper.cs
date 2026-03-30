using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace UnitTests1
{
    public class MockHolidaysMapper : IDataSource<Holiday>
    {
        private List<Holiday> _tempHols = new List<Holiday>();

        public Holiday Load(Guid id)
        {
            return _tempHols.FirstOrDefault(h => h.ID == id);
        }

        public IEnumerable<Holiday> LoadAll()
        {
            return _tempHols;
        }

        public void Save(Holiday item)
        {
            _tempHols.Add(item);
        }

        public void SaveAll(IEnumerable<Holiday> items)
        {
            _tempHols = items.ToList();
        }

        public void Delete(Holiday item)
        {
            _tempHols.RemoveAll(h => h.ID == item.ID);
        }

        public IEnumerable<Holiday> FindAll()
        {
            return _tempHols;
        }

        public Holiday? FindRevision(Guid id)
        {
            return _tempHols.FirstOrDefault(h => h.RevisionGuid == id);
        }

        public Holiday Insert(Holiday item)
        {
            _tempHols.Add(item);
            return item;
        }

        public void Purge(params Guid[] ids)
        {
            _tempHols = _tempHols.Where(h => !ids.Contains(h.RevisionGuid)).ToList();
        }

        public DateTime GetLastWriteTime()
        {
            return _tempHols.Count > 0 ? _tempHols.Max(h => h.LastModified) : DateTime.MinValue;
        }
    }
}
