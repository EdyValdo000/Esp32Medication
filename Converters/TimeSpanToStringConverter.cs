using System;
using Microsoft.Maui.Controls;

namespace Esp32Medication.Converters;

public class TimeSpanToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is TimeSpan ts)
        {
            return ts.ToString(@"hh\:mm");
        }
        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is string s && TimeSpan.TryParse(s, out var ts))
            return ts;
        return TimeSpan.Zero;
    }
}
