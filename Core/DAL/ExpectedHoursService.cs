using System;
using System.Collections.Generic;
using System.Linq;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;

namespace AssimilationSoftware.TimeKeeper.Core.DAL
{
    public class ExpectedHoursService : IExpectedHoursService
    {
        private Dictionary<DateTime, Holiday> _holidays;
        private readonly IMapper<Holiday> _holidayMapper;
        // TODO: private readonly Dictionary<DayOfWeek, DefaultDayProperties> _defaultWeek;
        private readonly Dictionary<DayOfWeek, decimal> _defaultHours;
        private readonly Dictionary<DayOfWeek, bool> _defaultWfh;

        public ExpectedHoursService(IMapper<Holiday> holidays, params decimal[] defaultHours)
        {
            _holidayMapper = holidays;
            Refresh();
            _defaultHours = new Dictionary<DayOfWeek, decimal>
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

        public ExpectedHoursService(IMapper<Holiday> holidays, decimal[] defaultHours, bool[] defaultWfh) : this(holidays, defaultHours)
        {
            _defaultWfh = new Dictionary<DayOfWeek, bool>
            {
                [DayOfWeek.Sunday] = defaultWfh[0],
                [DayOfWeek.Monday] = defaultWfh[1],
                [DayOfWeek.Tuesday] = defaultWfh[2],
                [DayOfWeek.Wednesday] = defaultWfh[3],
                [DayOfWeek.Thursday] = defaultWfh[4],
                [DayOfWeek.Friday] = defaultWfh[5],
                [DayOfWeek.Saturday] = defaultWfh[6],
            };

        }

        public decimal GetExpectedHours(DateTime date)
        {
            return _holidays.TryGetValue(date.Date, out var foundHoliday)
                ? foundHoliday.WorkHours
                : _defaultHours[date.DayOfWeek];
        }

        public bool GetExpectedWfh(DateTime date)
        {
            return _holidays.TryGetValue(date.Date, out var foundHoliday)
                ? foundHoliday.WorkedFromHome
                : _defaultWfh[date.DayOfWeek];
        }

        public decimal GetExpectedHours(DateTime start, DayOfWeek day)
        {
            // find the actual date within this week.
            var today = start.GoBackTo(DayOfWeek.Sunday).GoForthTo(day);
            return GetExpectedHours(today);
        }

        public bool GetExpectedWfh(DateTime start, DayOfWeek day)
        {
            // find the actual date within this week.
            var today = start.GoBackTo(DayOfWeek.Sunday).GoForthTo(day);
            return GetExpectedWfh(today);
        }

        public decimal GetExpectedHours(DateTime start, DateTime end)
        {
            decimal result = 0;
            for (var d = start; d <= end; d = d.AddDays(1))
            {
                result += GetExpectedHours(d);
            }
            return result;
        }

        public void Refresh()
        {
            _holidays = new Dictionary<DateTime, Holiday>();
            foreach (var h in _holidayMapper.LoadAll().ToList())
            {
                _holidays[h.Date] = h;
            }
        }

        public void SetExpectedHoursOverride(string name, DateTime date, decimal workHours, bool wfh)
        {
            if (_holidays.TryGetValue(date.Date, out _))
            {
                _holidays[date.Date] = new Holiday
                { Title = name, Date = date, ID = Guid.NewGuid(), WorkHours = workHours, WorkedFromHome = wfh };
                _holidayMapper.SaveAll(_holidays.Values.OrderBy(h => h.Date));
            }
            else
            {
                _holidayMapper.Save(new Holiday { Title = name, Date = date, ID = Guid.NewGuid(), WorkHours = workHours, WorkedFromHome = wfh });
            }
        }

        public void SetWfh(DateTime date, bool wfh = true)
        {
            if (_holidays.TryGetValue(date.Date, out var currentHoliday))
            {
                if (!wfh && currentHoliday.WorkHours == _defaultHours[currentHoliday.Date.DayOfWeek])
                {
                    // Not a WFH day and setting the default hours - just remove the record.
                    _holidays.Remove(currentHoliday.Date);
                }
                else
                {
                    _holidays[date.Date] = new Holiday
                    { Title = currentHoliday.Title, Date = date, ID = Guid.NewGuid(), WorkHours = currentHoliday.WorkHours, WorkedFromHome = wfh };
                }
                _holidayMapper.SaveAll(_holidays.Values.OrderBy(h => h.Date));
            }
            else
            {
                var workHours = GetExpectedHours(date);
                if (workHours > 0)
                {
                    _holidayMapper.Save(new Holiday { Title = "WFH", Date = date, ID = Guid.NewGuid(), WorkHours = workHours, WorkedFromHome = wfh });
                }
            }
        }

        public bool WorkedFromHome(DateTime date)
        {
            if (_holidays.TryGetValue(date.Date, out var foundHoliday))
            { 
                return foundHoliday.WorkedFromHome;
            }
            else
            {
                return _defaultWfh[date.DayOfWeek];
            }
        }

        public IEnumerable<Holiday> GetHolidays(DateTime minDate, DateTime maxDate)
        {
            return _holidayMapper.LoadAll().Where(h => minDate <= h.Date && h.Date <= maxDate);
        }
    }
}
