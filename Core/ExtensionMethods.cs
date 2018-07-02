using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Core
{
    public static class ExtensionMethods
    {
        /// <summary>
        /// Adds up a list of TimeSpans.
        /// </summary>
        /// <param name="timelist">The list of TimeSpan values to add.</param>
        /// <returns>The sum of all TimeSpans in the list.</returns>
        public static TimeSpan Sum(this IEnumerable<TimeSpan> timelist)
        {
            TimeSpan result = new TimeSpan(0);
            foreach (TimeSpan n in timelist)
            {
                result = result.Add(n);
            }
            return result;
        }

        public static int WeekNumber(this DateTime date)
        {
            // Add the number of days in the first week of the year.
            var jan1 = (int)(new DateTime(date.Year, 1, 1).DayOfWeek);
            // jan1.DayOfWeek if Sunday = 0.
            var week0days = (8 - jan1) % 7;
            return (date.DayOfYear + week0days) / 7;
        }

        public static string[] ToCsv(this Holiday item)
        {
            return new string[]
            {
                string.Format("{0:yyyy-MM-dd},{1},{2}", item.Date.Date, item.Title, item.ID)
            };
        }

        public static TimeSpan HoursToTimeSpan(this float f)
        {
            int hrs = (int)f;
            int mins = (int)(60 * (f - hrs));
            return new TimeSpan(hrs, mins, 0);
        }


        public static DateTime GoBackTo(this DateTime date, DayOfWeek day)
        {
            while (date.DayOfWeek != day)
            {
                date = date.AddDays(-1);
            }
            return date;
        }

        public static DateTime GoForthTo(this DateTime date, DayOfWeek day)
        {
            while (date.DayOfWeek != day)
            {
                date = date.AddDays(1);
            }
            return date;
        }
    }
}
