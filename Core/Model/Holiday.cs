using System;
using AssimilationSoftware.PimData.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public class Holiday : ModelObject
    {
        public string Title { get; set; }
        public DateTime Date { get; set; }
    }
}