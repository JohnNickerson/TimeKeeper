using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AssimilationSoftware.TimeKeeper.Core.Model
{

    public class DefaultWorkPattern : ModelObject
    {
        public DefaultWorkPattern(DateTime startDate, DateTime? endDate, string name, decimal weekdayHours, bool weekdayWfh)
        {
            ID = Guid.NewGuid();
            LastModified = DateTime.Now;
            StartDate = startDate;
            EndDate = endDate;
            Name = name;
            DefaultHours = new Dictionary<DayOfWeek, decimal>();
            DefaultWfh = new Dictionary<DayOfWeek, bool>();
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                DefaultHours[day] = weekdayHours;
                DefaultWfh[day] = weekdayWfh;
            }
            DefaultHours[DayOfWeek.Saturday] = 0;
            DefaultHours[DayOfWeek.Sunday] = 0;
            DefaultWfh[DayOfWeek.Saturday] = false;
            DefaultWfh[DayOfWeek.Sunday] = false;
        }


        public Dictionary<DayOfWeek, decimal> DefaultHours { get; set; }
        public Dictionary<DayOfWeek, bool> DefaultWfh { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Name { get; set; }
        public static DefaultWorkPattern Blank
        {
            get
            {
                var blank = new DefaultWorkPattern()
                {
                    DefaultHours = new Dictionary<DayOfWeek, decimal>(),
                    DefaultWfh = new Dictionary<DayOfWeek, bool>(),
                    EndDate = DateTime.MaxValue,
                    ID = Guid.Empty,
                    IsDeleted = false,
                    LastModified = DateTime.MinValue,
                    PrevRevision = Guid.Empty,
                    RevisionGuid = Guid.Empty,
                    Name = string.Empty,
                    StartDate = DateTime.MinValue
                };
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    blank.DefaultHours[day] = 0;
                    blank.DefaultWfh[day] = false;
                }
                return blank;
            }
        }

        public DefaultWorkPattern() : base()
        {
            ID = Guid.NewGuid();
            LastModified = DateTime.Now;
            DefaultHours = new Dictionary<DayOfWeek, decimal>();
            DefaultWfh = new Dictionary<DayOfWeek, bool>();
        }

        public override ModelObject Clone()
        {
            return new DefaultWorkPattern
            {
                DefaultHours = new Dictionary<DayOfWeek, decimal>(DefaultHours),
                DefaultWfh = new Dictionary<DayOfWeek, bool>(DefaultWfh),
                StartDate = StartDate,
                EndDate = EndDate,
                PrevRevision = PrevRevision,
                ID = ID,
                LastModified = LastModified,
                RevisionGuid = RevisionGuid,
                IsDeleted = IsDeleted,
                Name = Name
            };
        }

        public static bool TryParse(string pattern, out DefaultWorkPattern obj)
        {
            obj = new DefaultWorkPattern();
            bool result = true;
            if (!string.IsNullOrEmpty(pattern))
            {
                var tokens = pattern.Tokenise();
                DateTime dateResult;
                result &= DateTime.TryParse(tokens[0], out dateResult);
                obj.StartDate = dateResult;
                var hasEnd = DateTime.TryParse(tokens[1], out dateResult);
                if (hasEnd) obj.EndDate = dateResult;
                obj.Name = tokens[2];
                int dex = 3;
                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    result &= decimal.TryParse(tokens[dex], out decimal hours);
                    obj.DefaultHours[day] = hours;
                    result &= bool.TryParse(tokens[dex + 7], out bool wfh);
                    obj.DefaultWfh[day] = wfh;
                    dex++;
                }
                result &= Guid.TryParse(tokens[17], out Guid id);
                obj.ID = id;
                return result;
            }
            return false;
        }

        public string[] ToCsv()
        {
            List<string> result = new List<string>();
            result.Add(StartDate.ToString("yyyy-MM-dd"));
            result.Add(EndDate?.ToString("yyyy-MM-dd"));
            result.Add(Name);
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                result.Add(DefaultHours[day].ToString());
            }
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                result.Add(DefaultWfh[day].ToString());
            }
            result.Add(ID.ToString());
            return new[] { string.Join(",", result) };
        }
    }
}