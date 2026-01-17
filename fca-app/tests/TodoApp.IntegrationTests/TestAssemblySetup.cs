using System.Runtime.CompilerServices;

namespace TodoApp.IntegrationTests;

internal static class TestAssemblySetup
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        // Disable rate limiting for integration tests.
        // This must be set before any WebApplicationFactory is created.
        Environment.SetEnvironmentVariable("RateLimiting__EnableRateLimiting", "false");
    }
}
