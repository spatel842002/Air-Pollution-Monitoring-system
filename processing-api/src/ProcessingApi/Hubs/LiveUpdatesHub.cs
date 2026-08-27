using Microsoft.AspNetCore.SignalR;

namespace ProcessingApi.Hubs;

/// <summary>
/// SignalR hub the dashboard connects to for live telemetry/alert pushes. The
/// server-side pushes ("TelemetryReceived", "AlertRaised") come from
/// RedisBridgeService relaying messages off the Redis pub/sub channels, which
/// is also what lets this scale across multiple processing-api instances
/// (see Microsoft.AspNetCore.SignalR.StackExchangeRedis backplane wiring in
/// Program.cs).
/// </summary>
public sealed class LiveUpdatesHub : Hub
{
    public async Task SubscribeToDevice(string deviceId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(deviceId));
    }

    public async Task UnsubscribeFromDevice(string deviceId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(deviceId));
    }

    public static string GroupName(string deviceId) => $"device:{deviceId}";
}
