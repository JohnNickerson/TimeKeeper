using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Search;
using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("delete", HelpText = "Removes time log entries from the list by ID or date range.")]
    public class DeleteTimeLogOptions : GeneralOptions, ISearchSpecificationFactory<TimeLogEntry>
    {
        public ISearchSpecification<TimeLogEntry> GetSearchSpecification()
        {
            List<ISearchSpecification<TimeLogEntry>> result = new List<ISearchSpecification<TimeLogEntry>>();
            if (!string.IsNullOrEmpty(ID))
            {
                result.Add(new Core.Search.PartialIdSpecification(ID));
            }
            if (MinDate.HasValue)
            {
                result.Add(new MinDateSpecification(MinDate.Value));
            }

            if (MaxDate.HasValue)
            {
                result.Add(new MaxDateSpecification(MaxDate.Value));
            }

            return new AndSpecification<TimeLogEntry>(result.ToArray());
        }

        [Option('i', "id", HelpText = "The beginning of the ID of a time log entry to delete.")]
        public string ID { get; set; }

        [Option('f', "from", HelpText = "The date of the earliest records to delete.")]
        public DateTime? MinDate { get; set; }

        [Option('t', "to", HelpText = "The date of the latest records to delete.")]
        public DateTime? MaxDate { get; set; }
    }
}