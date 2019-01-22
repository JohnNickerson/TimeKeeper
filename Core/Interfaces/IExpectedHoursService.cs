using System;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        float GetExpectedHours(DateTime date);

        float GetExpectedHours(DateTime start, DayOfWeek day);
    }
}
