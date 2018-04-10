using AssimilationSoftware.PimData.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
