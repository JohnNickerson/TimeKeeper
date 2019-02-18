using AssimilationSoftware.Maroon.Model;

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
            return b.Project.ToLower() == project;
        }
    }
}
