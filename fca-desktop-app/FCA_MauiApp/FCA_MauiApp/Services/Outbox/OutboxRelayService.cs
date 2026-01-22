using FCA_MauiApp.Configuration;
using FCA_MauiApp.Models.Events;
using FCA_MauiApp.Services.Connectivity;
using FCA_MauiApp.Services.Kafka;
using FCA_MauiApp.Services.Session;
using Serilog;

namespace FCA_MauiApp.Services.Outbox;

/// <summary>
/// Background service that relays pending outbox events to Kafka.
/// </summary>
public class OutboxRelayService : IOutboxRelayService, IDisposable
{
    private readonly IOutboxService _outboxService;
    private readonly IKafkaProducerService _producerService;
    private readonly IConnectivityService _connectivityService;
    private readonly ISessionService _sessionService;
    private readonly KafkaSettings _kafkaSettings;
    private readonly CancellationTokenSource _cts = new();
    private Task? _relayTask;
    private bool _disposed;

    public OutboxRelayService(
        IOutboxService outboxService,
        IKafkaProducerService producerService,
        IConnectivityService connectivityService,
        ISessionService sessionService,
        KafkaSettings kafkaSettings)
    {
        _outboxService = outboxService;
        _producerService = producerService;
        _connectivityService = connectivityService;
        _sessionService = sessionService;
        _kafkaSettings = kafkaSettings;
    }

    public bool IsRunning => _relayTask != null && !_relayTask.IsCompleted;

    public void Start()
    {
        if (!_kafkaSettings.EnableKafkaProducer)
        {
            Log.Information("Outbox relay service is disabled (Kafka producer disabled)");
            return;
        }

        if (IsRunning)
        {
            Log.Warning("Outbox relay service is already running");
            return;
        }

        _relayTask = Task.Run(() => RelayLoopAsync(_cts.Token));
        Log.Information("Outbox relay service started");
    }

    public void Stop()
    {
        _cts.Cancel();
        Log.Information("Outbox relay service stopping...");
    }

    public async Task RelayNowAsync()
    {
        await RelayPendingEventsAsync();
    }

    private async Task RelayLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await RelayPendingEventsAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error in outbox relay loop");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(_kafkaSettings.OutboxRelayIntervalSeconds),
                    cancellationToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        Log.Information("Outbox relay service stopped");
    }

    private async Task RelayPendingEventsAsync()
    {
        // Check connectivity
        if (!_connectivityService.IsConnected)
        {
            Log.Debug("Offline - skipping outbox relay");
            return;
        }

        // Check session
        var session = _sessionService.CurrentSession;
        if (session?.Tenant == null)
        {
            Log.Debug("No active session with tenant - skipping outbox relay");
            return;
        }

        // Check producer readiness
        if (!_producerService.IsReady)
        {
            Log.Debug("Kafka producer not ready - skipping outbox relay");
            return;
        }

        // Get pending events
        var pendingEvents = await _outboxService.GetPendingEventsAsync();
        if (pendingEvents.Count == 0)
        {
            return;
        }

        Log.Debug("Relaying {Count} pending outbox events", pendingEvents.Count);

        foreach (var evt in pendingEvents)
        {
            try
            {
                var envelope = new ClientEventEnvelope
                {
                    EventId = evt.EventId,
                    EntityId = evt.EntityId,
                    EventType = evt.EventType,
                    UserId = evt.UserId,
                    TenantId = evt.TenantId,
                    ClientId = evt.ClientId,
                    LocalSequence = evt.LocalSequence,
                    ClientTimestamp = evt.ClientTimestamp,
                    Payload = evt.Payload
                };

                var success = await _producerService.PublishAsync(envelope);

                if (success)
                {
                    await _outboxService.MarkAsPublishedAsync(evt.EventId);
                }
                else
                {
                    await _outboxService.MarkAsFailedAsync(evt.EventId, "Publication failed");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error relaying event {EventId}", evt.EventId);
                await _outboxService.MarkAsFailedAsync(evt.EventId, ex.Message);
            }
        }

        // Cleanup old events (older than 7 days)
        try
        {
            var cleanupCount = await _outboxService.CleanupOldEventsAsync(DateTime.UtcNow.AddDays(-7));
            if (cleanupCount > 0)
            {
                Log.Information("Cleaned up {Count} old outbox events", cleanupCount);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Error cleaning up old outbox events");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Stop();
        _cts.Dispose();
    }
}
