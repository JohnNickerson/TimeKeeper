using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        decimal GetExpectedHours(DateTime date);

        [Obsolete]
        decimal GetExpectedHours(DateTime start, DayOfWeek day);

        decimal GetExpectedHours(DateTime start, DateTime end);

        [Obsolete]
        bool GetExpectedWfh(DateTime start, DayOfWeek day);

        IEnumerable<Holiday> GetHolidays(DateTime minDate, DateTime? maxDate);

        [Obsolete]
        Holiday GetHoliday(DateTime start, DayOfWeek day);

        Holiday GetHoliday(DateTime date);

        void Refresh();

        void SetExpectedHoursOverride(string name, DateTime date, decimal workHours, bool wfh);

        bool GetExpectedWfh(DateTime date);
    }
}
