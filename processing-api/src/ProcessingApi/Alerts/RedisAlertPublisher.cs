using System.Text.Json;
using ProcessingApi.Contracts;
using StackExchange.Redis;

namespace ProcessingApi.Alerts;

/// <summary>
/// Publishes alerts on a Redis pub/sub channel so the dashboard's SignalR hub
/// (which uses the same Redis instance as its backplane) can push them to
/// every connected browser in real time, and so the API scales horizontally
/// without alerts being missed by clients connected to a different instance.
/// </summary>
public sealed class RedisAlertPublisher : IAlertPublisher
{
    public const string ChannelName = "apms:alerts";

    private readonly IConnectionMultiplexer _redis;

    public RedisAlertPublisher(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task PublishAsync(DeviceAlert alert, CancellationToken cancellationToken)
    {
        var subscriber = _redis.GetSubscriber();
        var payload = JsonSerializer.Serialize(alert);
        await subscriber.PublishAsync(RedisChannel.Literal(ChannelName), payload);
    }
}
