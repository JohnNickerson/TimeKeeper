using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace UnitTests
{
    public class MockHolidaysMapper : AssimilationSoftware.PimData.Interfaces.IPimDataMapper<AssimilationSoftware.TimeKeeper.Core.Model.Holiday>
    {
        public Holiday Load(Guid id)
        {
            return null;
        }

        public List<Holiday> LoadAll()
        {
            return new List<Holiday>();
        }

        public void Save(Holiday item)
        {
        }

        public void SaveAll(List<Holiday> items)
        {
        }

        public void Delete(Holiday item)
        {
        }
    }
}
