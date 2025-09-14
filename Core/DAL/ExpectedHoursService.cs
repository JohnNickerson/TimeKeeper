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
        // TODO: Cache holidays inside the mapper, to avoid potential mismatches between this service and the stored data.
        // In Maroon 0.5, mappers should be doing this automatically.
        private Dictionary<DateTime, Holiday> _holidays;
        private readonly IMapper<Holiday> _holidayMapper;
        private List<DefaultWorkPattern> _workPatterns;
        private readonly IMapper<DefaultWorkPattern> _workPatternsMapper;

        public ExpectedHoursService(IMapper<Holiday> holidays, IMapper<DefaultWorkPattern> workPatterns)
        {
            _holidayMapper = holidays;
            _workPatternsMapper = workPatterns;
        }

        public decimal GetExpectedHours(DateTime date)
        {
            if (_holidays.TryGetValue(date.Date, out var foundHoliday))
            {
                return foundHoliday.WorkHours;
            }
            else
            {
                return GetWorkPattern(date)?.DefaultHours[date.DayOfWeek] ?? 8M;
            }
        }

        private DefaultWorkPattern GetWorkPattern(DateTime date)
        {
            if (_workPatterns == null)
            {
                Refresh();
            }
            var pattern = _workPatterns.Where(p => p.StartDate <= date && date <= (p.EndDate ?? date))
                .OrderBy(q => ((q.EndDate ?? date) - q.StartDate).TotalDays)
                .FirstOrDefault();
            return pattern;
        }

        public bool GetExpectedWfh(DateTime date)
        {
            if (_holidays == null)
            {
                Refresh();
            }
            if (_holidays.TryGetValue(date.Date, out var foundHoliday))
            {
                return foundHoliday.WorkedFromHome;
            }
            else
            {
                return GetWorkPattern(date)?.DefaultWfh[date.DayOfWeek] ?? true;
            }
        }

        [Obsolete("Use GetExpectedHours(DateTime start, DateTime end) instead")]
        public decimal GetExpectedHours(DateTime start, DayOfWeek day)
        {
            // find the actual date within this week.
            var today = start.GoBackTo(DayOfWeek.Sunday).GoForthTo(day);
            return GetExpectedHours(today);
        }

        [Obsolete("Use GetExpectedWfh(DateTime start, DateTime end) instead")]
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
            foreach (var h in _holidayMapper.LoadAll())
            {
                _holidays[h.Date] = h;
            }
            _workPatterns = new List<DefaultWorkPattern>();
            _workPatterns.AddRange(_workPatternsMapper.LoadAll());
            if (!_workPatterns.Any())
            {
                // TODO: Raise an error or something?
                _workPatterns.Add(DefaultWorkPattern.Blank);
            }
        }

        public void SetExpectedHoursOverride(string name, DateTime date, decimal workHours, bool wfh)
        {
            if (_holidays == null)
            {
                Refresh();
            }
            Holiday wfhDay = new Holiday
            {
                Title = name,
                Date = date,
                ID = Guid.NewGuid(),
                WorkHours = workHours,
                WorkedFromHome = wfh
            };
            if (_holidays.TryGetValue(date.Date, out _))
            {
                // Overwrite
                _holidays[date.Date] = wfhDay;
                _holidayMapper.SaveAll(_holidays.Values.OrderBy(h => h.Date));
            }
            else
            {
                // Add new holiday
                _holidays[date.Date] = wfhDay;
                _holidayMapper.Save(wfhDay);
            }
        }

        private Dictionary<DayOfWeek, T> ToDictionary<T>(T[] values)
        {
            var result = new Dictionary<DayOfWeek, T>();
            int i = 0;
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                result[day] = values[i];
                i++;
            }
            return result;
        }

        public void AddWorkPattern(DateTime startDay, DateTime? endDay, string name, decimal[] hours, bool[] wfh)
        {
            _workPatternsMapper.Save(new DefaultWorkPattern
            {
                DefaultHours = ToDictionary(hours),
                DefaultWfh = ToDictionary(wfh),
                EndDate = endDay,
                ID = Guid.NewGuid(),
                Name = name,
                StartDate = startDay,
            });
        }

        public void SetWfh(DateTime date, bool wfh = true)
        {
            if (_holidays == null)
            {
                Refresh();
            }
            if (_holidays.TryGetValue(date.Date, out var currentHoliday))
            {
                if (!wfh && currentHoliday.WorkHours == GetExpectedHours(currentHoliday.Date))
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
                    var wfhDay = new Holiday
                    {
                        Title = wfh ? "WFH" : "In Office",
                        Date = date,
                        ID = Guid.NewGuid(),
                        WorkHours = workHours,
                        WorkedFromHome = wfh
                    };
                    _holidays[date.Date] = wfhDay;
                    _holidayMapper.Save(wfhDay);
                }
            }
        }

        public IEnumerable<Holiday> GetHolidays(DateTime minDate, DateTime? maxDate = null)
        {
            return _holidayMapper.LoadAll().Where(h => minDate <= h.Date && h.Date <= (maxDate ?? minDate));
        }

        [Obsolete("Use GetHolidays(DateTime minDate, DateTime maxDate) and select the first item instead")]
        public Holiday GetHoliday(DateTime start, DayOfWeek day)
        {
            var today = start.GoBackTo(DayOfWeek.Sunday).GoForthTo(day);
            var hol = GetHolidays(today, today);
            return hol.FirstOrDefault();
        }

        public Holiday GetHoliday(DateTime date)
        {
            var hol = GetHolidays(date, date);
            return hol.FirstOrDefault();
        }

        public void UpdateWorkPattern(string iD, DateTime? startDay, DateTime? endDay, bool removeEndDate, string name, decimal[] hours, bool[] wfh)
        {
            var found = _workPatternsMapper.LoadAll().Where(w => w.ID.ToString().ToLower().StartsWith(iD.ToLower()));
            if (found.Count() == 1)
            {
                var foundItem = found.First();
                _workPatternsMapper.Delete(foundItem);
                foundItem.StartDate = startDay ?? foundItem.StartDate;
                if (removeEndDate) foundItem.EndDate = null;
                else if (endDay.HasValue) foundItem.EndDate = endDay.Value;
                foundItem.Name = String.IsNullOrEmpty(name) ? foundItem.Name : name;
                if (hours != null) foundItem.DefaultHours = ToDictionary(hours);
                if (wfh != null) foundItem.DefaultWfh = ToDictionary(wfh);
                _workPatternsMapper.Save(foundItem);
            }
        }
    }
}
