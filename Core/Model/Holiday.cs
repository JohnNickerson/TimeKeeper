using System;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public class Holiday : PimData.Model.ModelObject
    {
        public string Title { get; set; }
        public DateTime Date { get; set; }
    }
}