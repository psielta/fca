using System.Globalization;

namespace FCA_MauiApp.Converters;

/// <summary>
/// Converts a boolean to a checkmark symbol.
/// </summary>
public class BoolToCheckmarkConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isChecked)
        {
            return isChecked ? "✓" : "";
        }
        return "";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
