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
        private readonly IRepository<Holiday> _holidayMapper;
        private List<DefaultWorkPattern> _workPatterns;
        private readonly IRepository<DefaultWorkPattern> _workPatternsMapper;

        public ExpectedHoursService(IRepository<Holiday> holidays, IRepository<DefaultWorkPattern> workPatterns)
        {
            _holidayMapper = holidays;
            _workPatternsMapper = workPatterns;
        }

        public decimal GetExpectedHours(DateTime date)
        {
            if (_holidays == null)
            {
                Refresh();
            }
            if (_holidays.TryGetValue(date.Date, out var foundHoliday))
            {
                return foundHoliday.WorkHours;
            }
            else
            {
                return GetWorkPattern(date)?.DefaultHours[date.DayOfWeek] ?? 8M;
            }
        }

        public DefaultWorkPattern GetWorkPattern(DateTime date)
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
            foreach (var h in _holidayMapper.FindAll())
            {
                _holidays[h.Date] = h;
            }
            _workPatterns = new List<DefaultWorkPattern>();
            _workPatterns.AddRange(_workPatternsMapper.FindAll());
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
            if (_holidays.TryGetValue(date.Date, out var currentValue))
            {
                // Overwrite
                currentValue.Title = name;
                currentValue.WorkHours = workHours;
                currentValue.WorkedFromHome = wfh;
                _holidays[date.Date] = currentValue;
                _holidayMapper.Update(currentValue);
            }
            else
            {
                // Add new holiday
                Holiday wfhDay = new Holiday
                {
                    Title = name,
                    Date = date,
                    ID = Guid.NewGuid(),
                    WorkHours = workHours,
                    WorkedFromHome = wfh
                };
                _holidays[date.Date] = wfhDay;
                _holidayMapper.Create(wfhDay);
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
            _workPatternsMapper.Create(new DefaultWorkPattern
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

            DefaultWorkPattern defaultWorkPattern = GetWorkPattern(date);
            var defaultHours = defaultWorkPattern?.DefaultHours[date.DayOfWeek] ?? 8M;
            var defaultWfh = defaultWorkPattern?.DefaultWfh[date.DayOfWeek] ?? false;

            if (_holidays.TryGetValue(date.Date, out var currentHoliday))
            {
                // We already have a holiday record for this date. We need to update it.
                // If we are resetting WFH to default, and it has standard hours, remove the existing record.
                if (wfh == defaultWfh && currentHoliday.WorkHours == defaultHours)
                {
                    _holidays.Remove(currentHoliday.Date);
                }
                else
                {
                    // We are adjusting an existing holiday.
                    currentHoliday.WorkedFromHome = wfh;
                    _holidayMapper.Update(currentHoliday);
                }
            }
            else
            {
                var workHours = defaultHours;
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
                    _holidayMapper.Create(wfhDay);
                }
                else
                {
                    Console.WriteLine($"No work hours for {date:yyyy-MM-dd}. Not creating a holiday record.");
                }
            }
        }

        public IEnumerable<Holiday> GetHolidays(DateTime minDate, DateTime? maxDate = null)
        {
            return _holidayMapper.FindAll().Where(h => minDate <= h.Date && h.Date <= (maxDate ?? minDate));
        }

        public Holiday GetHoliday(DateTime date)
        {
            var hol = GetHolidays(date, date);
            return hol.FirstOrDefault();
        }

        public void UpdateWorkPattern(string iD, DateTime? startDay, DateTime? endDay, bool removeEndDate, string name, decimal[] hours, bool[] wfh)
        {
            var found = _workPatternsMapper.FindAll().Where(w => w.ID.ToString().ToLower().StartsWith(iD.ToLower()));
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
                _workPatternsMapper.Update(foundItem);
            }
        }
    }
}
