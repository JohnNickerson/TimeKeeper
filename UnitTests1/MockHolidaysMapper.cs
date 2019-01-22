using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.PimData.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace UnitTests1
{
    public class MockHolidaysMapper : IPimDataMapper<Holiday>
    {
        private List<Holiday> _tempHols = new List<Holiday>();

        public Holiday Load(Guid id)
        {
            return _tempHols.FirstOrDefault(h => h.ID == id);
        }

        public List<Holiday> LoadAll()
        {
            return _tempHols;
        }

        public void Save(Holiday item)
        {
            _tempHols.Add(item);
        }

        public void SaveAll(List<Holiday> items)
        {
            _tempHols = items;
        }

        public void Delete(Holiday item)
        {
            _tempHols.RemoveAll(h => h.ID == item.ID);
        }
    }
}
