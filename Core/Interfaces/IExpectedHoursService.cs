using System;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        double GetExpectedHours(DateTime date);

        double GetExpectedHours(DateTime start, DayOfWeek day);

        double GetExpectedHours(DateTime start, DateTime end);

        void Refresh();

        void SetExpectedHoursOverride(string name, DateTime date, double workHours, bool wfh);
        
        bool WorkedFromHome(DateTime date);
    }
}
