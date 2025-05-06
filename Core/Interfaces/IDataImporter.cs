using System.Collections.Generic;
using AssimilationSoftware.Maroon.Model;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IDataImporter
    {
        IEnumerable<TimeLogEntry> LoadAll();
    }
}