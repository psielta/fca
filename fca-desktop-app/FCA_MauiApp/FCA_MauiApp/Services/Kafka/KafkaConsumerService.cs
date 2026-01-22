using Confluent.Kafka;
using FCA_MauiApp.Configuration;
using FCA_MauiApp.Services.Session;
using FCA_MauiApp.Services.Sync;
using Microsoft.Extensions.Logging;

namespace FCA_MauiApp.Services.Kafka;

/// <summary>
/// Background service that consumes Kafka events for todo synchronization.
/// Features automatic reconnection when connection is lost or tenant changes.
/// </summary>
public class KafkaConsumerService : IKafkaConsumerService, IDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ISessionService _sessionService;
    private readonly KafkaSettings _settings;
    private readonly ILogger<KafkaConsumerService> _logger;

    private CancellationTokenSource? _cts;
    private Task? _consumeTask;
    private bool _isConnected;
    private string? _currentTopic;
    private Guid? _currentTenantId;
    private bool _disposed;

    public bool IsConnected => _isConnected;
    public string? CurrentTopic => _currentTopic;
    public event EventHandler<bool>? ConnectionStatusChanged;

    public KafkaConsumerService(
        IServiceProvider serviceProvider,
        ISessionService sessionService,
        KafkaSettings settings,
        ILogger<KafkaConsumerService> logger)
    {
        _serviceProvider = serviceProvider;
        _sessionService = sessionService;
        _settings = settings;
        _logger = logger;
    }

    /// <summary>
    /// Starts the Kafka consumer background loop.
    /// </summary>
    public void Start()
    {
        if (!_settings.EnableKafkaConsumer)
        {
            _logger.LogInformation("Kafka consumer is disabled in settings");
            return;
        }

        _cts = new CancellationTokenSource();
        _consumeTask = Task.Run(() => ExecuteAsync(_cts.Token));
        _logger.LogInformation("Kafka consumer service started");
    }

    /// <summary>
    /// Stops the Kafka consumer.
    /// </summary>
    public async Task StopAsync()
    {
        if (_cts == null) return;

        _logger.LogInformation("Stopping Kafka consumer service");
        _cts.Cancel();

        if (_consumeTask != null)
        {
            try
            {
                await _consumeTask;
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }

        _cts.Dispose();
        _cts = null;
        _consumeTask = null;

        SetConnectionStatus(false);
        _currentTopic = null;
        _currentTenantId = null;
    }

    private async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Kafka consumer loop starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConnectAndConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Kafka consumer stopped by cancellation");
                break;
            }
            catch (Exception ex)
            {
                SetConnectionStatus(false);
                _logger.LogWarning(ex, "Kafka disconnected, reconnecting in {Delay}s", _settings.ReconnectDelaySeconds);

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(_settings.ReconnectDelaySeconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        _logger.LogInformation("Kafka consumer loop ended");
    }

    private async Task ConnectAndConsumeAsync(CancellationToken ct)
    {
        // Wait for a valid session with tenant info
        var tenantId = await WaitForTenantAsync(ct);
        if (tenantId == null)
        {
            return;
        }

        _currentTenantId = tenantId;
        _currentTopic = _settings.GetTopicName(tenantId.Value);

        _logger.LogInformation("Connecting to Kafka topic: {Topic}", _currentTopic);

        var config = new ConsumerConfig
        {
            BootstrapServers = _settings.BootstrapServers,
            GroupId = _settings.GetConsumerGroupId(),
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = _settings.EnableAutoCommit,
            SessionTimeoutMs = _settings.SessionTimeoutMs
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, e) =>
            {
                _logger.LogError("Kafka consumer error: {Reason} (Code: {Code})", e.Reason, e.Code);
                if (e.IsFatal)
                {
                    SetConnectionStatus(false);
                }
            })
            .SetLogHandler((_, log) =>
            {
                _logger.LogDebug("Kafka: {Message}", log.Message);
            })
            .Build();

        consumer.Subscribe(_currentTopic);
        SetConnectionStatus(true);
        _logger.LogInformation("Subscribed to Kafka topic: {Topic}", _currentTopic);

        try
        {
            while (!ct.IsCancellationRequested)
            {
                // Check if tenant changed
                var currentSession = _sessionService.CurrentSession;
                var sessionTenantId = currentSession?.Tenant?.TenantId;

                if (sessionTenantId != _currentTenantId)
                {
                    _logger.LogInformation("Tenant changed from {Old} to {New}, reconnecting", _currentTenantId, sessionTenantId);
                    break;
                }

                try
                {
                    var result = consumer.Consume(TimeSpan.FromSeconds(1));
                    if (result != null)
                    {
                        await ProcessMessageAsync(result.Message.Value, ct);
                    }
                }
                catch (ConsumeException ex)
                {
                    _logger.LogWarning(ex, "Error consuming Kafka message");
                }
            }
        }
        finally
        {
            consumer.Close();
            SetConnectionStatus(false);
            _logger.LogInformation("Unsubscribed from Kafka topic: {Topic}", _currentTopic);
        }
    }

    private async Task<Guid?> WaitForTenantAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var session = _sessionService.CurrentSession;
            var tenantId = session?.Tenant?.TenantId;

            if (tenantId.HasValue && tenantId.Value != Guid.Empty)
            {
                return tenantId;
            }

            _logger.LogDebug("Waiting for valid session with tenant info...");
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }

        return null;
    }

    private async Task ProcessMessageAsync(string messageValue, CancellationToken ct)
    {
        _logger.LogDebug("Received Kafka message: {Message}", messageValue);

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ITodoSyncService>();
            await syncService.ProcessEventAsync(messageValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Kafka message");
        }
    }

    private void SetConnectionStatus(bool connected)
    {
        if (_isConnected != connected)
        {
            _isConnected = connected;
            ConnectionStatusChanged?.Invoke(this, connected);
            _logger.LogInformation("Kafka connection status: {Status}", connected ? "Connected" : "Disconnected");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _cts?.Cancel();
        _cts?.Dispose();

        GC.SuppressFinalize(this);
    }
}
