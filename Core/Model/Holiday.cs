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
        public override ModelObject Clone()
        {
            return new Holiday()
            {
                Date = Date,
                Title = Title,
                PrevRevision = PrevRevision,
                ID = ID,
                LastModified = LastModified,
                RevisionGuid = RevisionGuid,
                WorkHours = WorkHours,
                IsDeleted = IsDeleted,
                WorkedFromHome = WorkedFromHome
            };
        }
    }
}