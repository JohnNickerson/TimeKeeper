using AssimilationSoftware.PimData.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class ProjectSpecification : ISearchSpecification<TimeLogEntry>
    {
        private string project;

        public ProjectSpecification(string project)
        {
            this.project = project.ToLower();
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return b.Ticket.ToLower() == project;
        }
    }
}
