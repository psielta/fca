namespace TodoApp.WebApi.Configuration;

public class SecurityHeadersSettings
{
    public const string SectionName = "SecurityHeaders";

    public bool EnableHsts { get; set; } = true;
    public int HstsMaxAgeSeconds { get; set; } = 31536000; // 1 year
    public bool HstsIncludeSubDomains { get; set; } = true;

    public string XFrameOptions { get; set; } = "DENY";
    public string XContentTypeOptions { get; set; } = "nosniff";
    public string ReferrerPolicy { get; set; } = "strict-origin-when-cross-origin";
    public string PermissionsPolicy { get; set; } = "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()";

    // Restrictive CSP for APIs (doesn't serve HTML)
    public string ContentSecurityPolicy { get; set; } = "default-src 'none'; frame-ancestors 'none'";
}
