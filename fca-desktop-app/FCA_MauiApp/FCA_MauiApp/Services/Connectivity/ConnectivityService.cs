using Serilog;

namespace FCA_MauiApp.Services.Connectivity;

/// <summary>
/// Service for monitoring network connectivity using MAUI Connectivity API.
/// </summary>
public class ConnectivityService : IConnectivityService, IDisposable
{
    public event EventHandler<bool>? ConnectivityChanged;

    public ConnectivityService()
    {
        Microsoft.Maui.Networking.Connectivity.ConnectivityChanged += OnConnectivityChanged;
        Log.Debug("ConnectivityService initialized. IsConnected: {IsConnected}", IsConnected);
    }

    public bool IsConnected =>
        Microsoft.Maui.Networking.Connectivity.NetworkAccess == NetworkAccess.Internet;

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        var isConnected = e.NetworkAccess == NetworkAccess.Internet;
        Log.Information("Connectivity changed. IsConnected: {IsConnected}", isConnected);
        ConnectivityChanged?.Invoke(this, isConnected);
    }

    public void Dispose()
    {
        Microsoft.Maui.Networking.Connectivity.ConnectivityChanged -= OnConnectivityChanged;
    }
}
