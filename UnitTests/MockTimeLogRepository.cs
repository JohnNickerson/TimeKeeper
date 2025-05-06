using System;
using System.Collections.Generic;
using System.Text;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;

namespace UnitTests1
{
    class MockTimeLogRepository : IRepository<TimeLogEntry>
    {
        public TimeLogEntry Find(Guid id)
        {
            throw new NotImplementedException();
        }

        public IEnumerable<TimeLogEntry> FindAll()
        {
            throw new NotImplementedException();
        }

        public void Create(TimeLogEntry entity)
        {
            throw new NotImplementedException();
        }

        public void Delete(TimeLogEntry entity)
        {
            throw new NotImplementedException();
        }

        public void Update(TimeLogEntry entity)
        {
            throw new NotImplementedException();
        }

        public void SaveChanges()
        {
            throw new NotImplementedException();
        }

        public IEnumerable<TimeLogEntry> Items { get; }
    }
}
