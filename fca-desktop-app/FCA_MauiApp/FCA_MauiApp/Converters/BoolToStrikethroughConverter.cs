using System.Globalization;

namespace FCA_MauiApp.Converters;

/// <summary>
/// Converts a boolean value to TextDecorations for strikethrough effect.
/// True = Strikethrough, False = None
/// </summary>
public class BoolToStrikethroughConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isCompleted && isCompleted)
        {
            return TextDecorations.Strikethrough;
        }
        return TextDecorations.None;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
