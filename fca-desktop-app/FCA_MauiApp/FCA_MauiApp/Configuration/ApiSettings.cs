namespace FCA_MauiApp.Configuration;

public class ApiSettings
{
    public const string DefaultBaseUrl = "http://localhost:5000";

    public string BaseUrl { get; set; } = DefaultBaseUrl;
    public int TimeoutSeconds { get; set; } = 30;
    public bool EnableLogging { get; set; } = true;

    public static ApiSettings Default => new();
}
