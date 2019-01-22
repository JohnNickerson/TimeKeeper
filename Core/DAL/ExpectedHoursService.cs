using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.PimData.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class ExpectedHoursService : IExpectedHoursService
    {
        private readonly List<Holiday> _holidays;
        private readonly Dictionary<DayOfWeek, float> _defaultHours;

        public ExpectedHoursService(IPimDataMapper<Holiday> holidays, params float[] defaultHours)
        {
            _holidays = holidays.LoadAll().ToList();
            _defaultHours = new Dictionary<DayOfWeek, float>
            {
                [DayOfWeek.Sunday] = defaultHours[0],
                [DayOfWeek.Monday] = defaultHours[1],
                [DayOfWeek.Tuesday] = defaultHours[2],
                [DayOfWeek.Wednesday] = defaultHours[3],
                [DayOfWeek.Thursday] = defaultHours[4],
                [DayOfWeek.Friday] = defaultHours[5],
                [DayOfWeek.Saturday] = defaultHours[6]
            };
        }

        public float GetExpectedHours(DateTime date)
        {
            if (_holidays.Any(h => h.Date.Date == date.Date))
            {
                return 0;
				// TODO: return holidays.Where(h => h.Date.Date == date.Date).Multiplier * defaultHours[date.DayOfWeek];
            }

            return _defaultHours[date.DayOfWeek];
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
