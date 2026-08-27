using Microsoft.AspNetCore.SignalR;
using ProcessingApi.Alerts;
using ProcessingApi.Contracts;
using ProcessingApi.Hubs;
using StackExchange.Redis;
using System.Text.Json;

namespace ProcessingApi.Live;

/// <summary>
/// Subscribes to the Redis pub/sub channels that TelemetryLivePublisher and
/// RedisAlertPublisher write to, and relays each message to the matching
/// SignalR group. Every processing-api instance runs its own copy of this
/// service, so a message published from any instance reaches every browser
/// connected to any instance.
/// </summary>
public sealed class RedisBridgeService : BackgroundService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IHubContext<LiveUpdatesHub> _hubContext;
    private readonly ILogger<RedisBridgeService> _logger;

    public RedisBridgeService(
        IConnectionMultiplexer redis,
        IHubContext<LiveUpdatesHub> hubContext,
        ILogger<RedisBridgeService> logger)
    {
        _redis = redis;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var subscriber = _redis.GetSubscriber();

        await subscriber.SubscribeAsync(RedisChannel.Literal(TelemetryLivePublisher.ChannelName), async (_, value) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<TelemetryMessage>(value.ToString());
                if (message is null)
                {
                    return;
                }
                await _hubContext.Clients.Group(LiveUpdatesHub.GroupName(message.DeviceId))
                    .SendAsync("TelemetryReceived", message, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to relay telemetry live-update to SignalR clients");
            }
        });

        await subscriber.SubscribeAsync(RedisChannel.Literal(RedisAlertPublisher.ChannelName), async (_, value) =>
        {
            try
            {
                var alert = JsonSerializer.Deserialize<DeviceAlert>(value.ToString());
                if (alert is null)
                {
                    return;
                }
                await _hubContext.Clients.Group(LiveUpdatesHub.GroupName(alert.DeviceId))
                    .SendAsync("AlertRaised", alert, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to relay alert live-update to SignalR clients");
            }
        });

        // Subscriptions above are event-driven; just wait here until shutdown.
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Expected on graceful shutdown.
        }
    }
}
