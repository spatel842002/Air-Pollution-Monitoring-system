using System.Text.Json;
using ProcessingApi.Contracts;
using StackExchange.Redis;

namespace ProcessingApi.Live;

/// <summary>Publishes a processed reading to Redis so every processing-api
/// instance's RedisBridgeService can relay it to its own connected SignalR
/// clients -- this is the "Redis Pub/Sub for scaled live updates" piece.</summary>
public sealed class TelemetryLivePublisher : ITelemetryLivePublisher
{
    public const string ChannelName = "apms:telemetry";

    private readonly IConnectionMultiplexer _redis;

    public TelemetryLivePublisher(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task PublishAsync(TelemetryMessage message)
    {
        var subscriber = _redis.GetSubscriber();
        var payload = JsonSerializer.Serialize(message);
        await subscriber.PublishAsync(RedisChannel.Literal(ChannelName), payload);
    }
}
