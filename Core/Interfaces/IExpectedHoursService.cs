using System;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        decimal GetExpectedHours(DateTime date);

        decimal GetExpectedHours(DateTime start, DayOfWeek day);

        decimal GetExpectedHours(DateTime start, DateTime end);

        void Refresh();

        void SetExpectedHoursOverride(string name, DateTime date, decimal workHours, bool wfh);
        
        bool WorkedFromHome(DateTime date);
    }
}
