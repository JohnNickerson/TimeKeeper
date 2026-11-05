using System;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public class Holiday : ModelObject
    {
        public string Title { get; set; }
        public DateTime Date { get; set; }
        public decimal WorkHours { get; set; }
        public bool WorkedFromHome { get; set; }

        public string[] ToCsv()
        {
            return new[]
            {
                $"{Date.Date:yyyy-MM-dd},{Title},{ID},{WorkHours},{WorkedFromHome},{RevisionGuid},{PrevRevision},{MergeRevision}"
            };
        }
    }
}