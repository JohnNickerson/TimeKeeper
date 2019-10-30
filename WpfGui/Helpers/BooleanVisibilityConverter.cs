using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AssimilationSoftware.TimeKeeper.Wpf.Helpers
{
    [ValueConversion(typeof(bool), typeof(string))]
    public class BooleanVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is bool)) return null;
            var visibleTruth = (bool) value;
            return visibleTruth ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}