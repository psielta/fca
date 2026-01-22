using System.Globalization;

namespace FCA_MauiApp.Converters;

/// <summary>
/// Converts a boolean loading state to different text values.
/// Parameter format: "NormalText|LoadingText"
/// </summary>
public class LoadingTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not bool isLoading)
            return parameter?.ToString()?.Split('|').FirstOrDefault() ?? string.Empty;

        var texts = parameter?.ToString()?.Split('|') ?? Array.Empty<string>();
        if (texts.Length < 2)
            return texts.FirstOrDefault() ?? string.Empty;

        return isLoading ? texts[1] : texts[0];
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
