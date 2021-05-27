using System;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        float GetExpectedHours(DateTime date);

        float GetExpectedHours(DateTime start, DayOfWeek day);

        float GetExpectedHours(DateTime start, DateTime end);

        void Refresh();

        void SetExpectedHoursOverride(string name, DateTime date, float workHours, bool wfh);
        
        bool WorkedFromHome(DateTime date);
    }
}
