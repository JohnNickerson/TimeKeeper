using System;
using System.Windows.Data;
using AssimilationSoftware.TimeKeeper.Core;

namespace AssimilationSoftware.TimeKeeper.Wpf.Helpers
{
    [ValueConversion(typeof(TimeSpan), typeof(string))]
    public class TimeSpanVerbaliseConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null) return null;
            var duration = (TimeSpan)value;
            var summary = duration.Verbalise();
            // Round down to whole minutes before rounding off, just to match Excel's rounding behaviour.
            summary.AppendFormat(" ({0:0.00})", Math.Round(Math.Floor(duration.TotalMinutes) / 15) / 4.0);
            return summary.ToString();

        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
