using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace UnitTests1
{
    public class MockHolidaysMapper : IMapper<Holiday>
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
    }
}
