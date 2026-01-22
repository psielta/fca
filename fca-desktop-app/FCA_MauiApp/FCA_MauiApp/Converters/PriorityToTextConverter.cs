using System.Globalization;
using FCA_MauiApp.Models.Enums;

namespace FCA_MauiApp.Converters;

/// <summary>
/// Converts a TodoPriority value to a text label for UI display.
/// </summary>
public class PriorityToTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is TodoPriority priority)
        {
            return priority switch
            {
                TodoPriority.Critical => "Critical",
                TodoPriority.High => "High",
                TodoPriority.Medium => "Medium",
                TodoPriority.Low => "Low",
                _ => "None"
            };
        }
        return "None";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
