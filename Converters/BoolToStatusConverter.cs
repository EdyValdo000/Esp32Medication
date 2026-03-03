using System;
using Microsoft.Maui.Controls;

namespace Esp32Medication.Converters;

public class BoolToStatusConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is bool b)
            return b ? "Ativo" : "Inativo";
        return "Inativo";
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is string s)
            return s.Equals("Ativo", StringComparison.OrdinalIgnoreCase);
        return false;
    }
}
