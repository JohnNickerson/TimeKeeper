using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.Interfaces
{
    public interface IExpectedHoursService
    {
        float GetExpectedHours(DateTime date);

        float GetExpectedHours(DateTime start, DayOfWeek day);
    }
}
