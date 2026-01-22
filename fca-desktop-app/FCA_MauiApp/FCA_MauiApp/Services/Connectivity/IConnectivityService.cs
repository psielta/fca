namespace FCA_MauiApp.Services.Connectivity;

/// <summary>
/// Service for monitoring network connectivity status.
/// </summary>
public interface IConnectivityService
{
    /// <summary>
    /// Checks if the device currently has internet connectivity.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Event raised when connectivity status changes.
    /// </summary>
    event EventHandler<bool>? ConnectivityChanged;
}
