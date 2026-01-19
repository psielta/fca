using System.Globalization;

namespace FCA_MauiApp.Converters;

/// <summary>
/// Converts a boolean to a color for completed/uncompleted state.
/// </summary>
public class BoolToCompletedColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isCompleted)
        {
            // Green for completed, Gray for not completed
            return isCompleted
                ? Color.FromArgb("#22C55E")  // Green
                : Color.FromArgb("#9CA3AF"); // Gray
        }
        return Color.FromArgb("#9CA3AF");
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
