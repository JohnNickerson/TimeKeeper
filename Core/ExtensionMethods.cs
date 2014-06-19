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
    }
}
