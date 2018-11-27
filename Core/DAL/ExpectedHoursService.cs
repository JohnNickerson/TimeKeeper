using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class ExpectedHoursService : IExpectedHoursService
    {
        private readonly List<Holiday> holidays;
        private readonly Dictionary<DayOfWeek, float> defaultHours;

        public ExpectedHoursService(PimData.Interfaces.IPimDataMapper<Holiday> holidays, params float[] _defaultHours)
        {
            this.holidays = holidays.LoadAll().ToList();
            defaultHours = new Dictionary<DayOfWeek, float>();
            defaultHours[DayOfWeek.Sunday] = _defaultHours[0];
            defaultHours[DayOfWeek.Monday] = _defaultHours[1];
            defaultHours[DayOfWeek.Tuesday] = _defaultHours[2];
            defaultHours[DayOfWeek.Wednesday] = _defaultHours[3];
            defaultHours[DayOfWeek.Thursday] = _defaultHours[4];
            defaultHours[DayOfWeek.Friday] = _defaultHours[5];
            defaultHours[DayOfWeek.Saturday] = _defaultHours[6];
        }

        public float GetExpectedHours(DateTime date)
        {
            if (holidays.Any(h => h.Date.Date == date.Date))
            {
                return 0;
				// TODO: return holidays.Where(h => h.Date.Date == date.Date).Multiplier * defaultHours[date.DayOfWeek];
            }
            else
            {
                return defaultHours[date.DayOfWeek];
            }
        }

        public float GetExpectedHours(DateTime start, DayOfWeek day)
        {
            // find the actual date within this week.
            var today = start.GoBackTo(DayOfWeek.Sunday).GoForthTo(day);
            return GetExpectedHours(today);
        }
		
		public float GetExpectedHours(DateTime start, DateTime end)
		{
			float result = 0;
			for (var d = start; d <= end; d = d.AddDays(1))
			{
				result += GetExpectedHours(d);
			}
			return result;
		}
    }
}
