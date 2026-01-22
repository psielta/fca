using FCA_MauiApp.Services.Session;

namespace FCA_MauiApp.Services.Auth;

/// <summary>
/// HTTP message handler that automatically adds authentication token to requests.
/// </summary>
public class AuthenticatedHttpClientHandler : DelegatingHandler
{
    private readonly ISessionService _sessionService;

    public AuthenticatedHttpClientHandler(ISessionService sessionService)
    {
        _sessionService = sessionService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = _sessionService.GetToken();
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
