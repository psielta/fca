namespace TodoApp.WebApi.Configuration;

public class CorsSettings
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
    public string[] AllowedMethods { get; set; } = ["GET", "POST", "PUT", "DELETE", "PATCH"];
    public string[] AllowedHeaders { get; set; } = ["Content-Type", "Authorization", "X-Correlation-Id"];
    public string[] ExposedHeaders { get; set; } = ["X-Correlation-Id"];
    public bool AllowCredentials { get; set; } = true;
    public int MaxAgeSeconds { get; set; } = 600;
}
