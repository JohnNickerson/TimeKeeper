using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace UnitTests1
{
    internal class MockWorkPatternMapper : IMapper<DefaultWorkPattern>
    {
        public MockWorkPatternMapper()
        {
        }

        public void Delete(DefaultWorkPattern item)
        {
            throw new NotImplementedException();
        }

        public DefaultWorkPattern Load(Guid id)
        {
            throw new NotImplementedException();
        }

        public IEnumerable<DefaultWorkPattern> LoadAll()
        {
            throw new NotImplementedException();
        }

        public void Save(DefaultWorkPattern item)
        {
            throw new NotImplementedException();
        }

        public void SaveAll(IEnumerable<DefaultWorkPattern> items)
        {
            throw new NotImplementedException();
        }
    }
}
