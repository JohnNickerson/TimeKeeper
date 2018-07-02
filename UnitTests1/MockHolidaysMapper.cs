using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace UnitTests1
{
    public class MockHolidaysMapper : AssimilationSoftware.PimData.Interfaces.IPimDataMapper<AssimilationSoftware.TimeKeeper.Core.Model.Holiday>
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
