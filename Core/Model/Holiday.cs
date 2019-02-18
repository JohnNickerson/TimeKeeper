using System;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{
    public class Holiday : ModelObject
    {
        public string Title { get; set; }
        public DateTime Date { get; set; }
    }
}