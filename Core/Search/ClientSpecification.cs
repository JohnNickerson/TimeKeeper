using AssimilationSoftware.PimData.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class ClientSpecification : ISearchSpecification<TimeLogEntry>
    {
        private string client;

        public ClientSpecification(string client)
        {
            this.client = client.ToLower();
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return b.Client.ToLower() == client;
        }
    }
}
