using System;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        float GetExpectedHours(DateTime date);

        float GetExpectedHours(DateTime start, DayOfWeek day);

        float GetExpectedHours(DateTime start, DateTime end);

        void Refresh();
    }
}
