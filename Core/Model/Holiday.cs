using System;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public class Holiday : ModelObject
    {
        public string Title { get; set; }
        public DateTime Date { get; set; }
        public float WorkHours { get; set; }
        public override object Clone()
        {
            return new Holiday()
            {
                Date = Date,
                Title = Title,
                Revision = Revision,
                ID = ID,
                LastModified = LastModified,
                RevisionGuid = RevisionGuid,
                WorkHours = WorkHours
            };
        }
    }
}