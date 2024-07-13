using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        decimal GetExpectedHours(DateTime date);

        decimal GetExpectedHours(DateTime start, DayOfWeek day);

        decimal GetExpectedHours(DateTime start, DateTime end);

        bool GetExpectedWfh(DateTime start, DayOfWeek day);

        IEnumerable<Holiday> GetHolidays(DateTime minDate, DateTime maxDate);

        Holiday GetHoliday(DateTime start, DayOfWeek day);

        void Refresh();

        void SetExpectedHoursOverride(string name, DateTime date, decimal workHours, bool wfh);

        bool WorkedFromHome(DateTime date);
    }
}
