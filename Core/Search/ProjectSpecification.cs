using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Search
{
    public class ProjectSpecification : ISearchSpecification<TimeLogEntry>
    {
        private readonly string _project;

        public ProjectSpecification(string project)
        {
            _project = project.ToLower();
        }

        public bool IsSatisfiedBy(TimeLogEntry b)
        {
            return b.Project.ToLower().Contains(_project);
        }
    }
}
