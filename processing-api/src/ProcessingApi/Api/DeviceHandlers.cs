using ProcessingApi.Storage;

namespace ProcessingApi.Api;

/// <summary>
/// The actual endpoint logic behind DeviceEndpoints' route mappings, pulled
/// out into plain static methods so contract tests can call them directly
/// against fake stores without needing a full ASP.NET Core host (and
/// therefore without needing real DynamoDB/S3/SQS/Redis connections just to
/// test HTTP-layer behavior).
/// </summary>
public static class DeviceHandlers
{
    public static async Task<IResult> ListDevices(IDeviceReadingsStore store, CancellationToken ct)
    {
        var deviceIds = await store.ListKnownDeviceIdsAsync(ct);
        var summaries = new List<object>();
        foreach (var deviceId in deviceIds)
        {
            var latest = await store.GetLatestAsync(deviceId, ct);
            summaries.Add(new { deviceId, latest });
        }
        return Results.Ok(summaries);
    }

    public static async Task<IResult> GetLatestReading(string deviceId, IDeviceReadingsStore store, CancellationToken ct)
    {
        var latest = await store.GetLatestAsync(deviceId, ct);
        return latest is null ? Results.NotFound() : Results.Ok(latest);
    }

    public static async Task<IResult> GetDeviceHistory(
        string deviceId, int? limit, IDeviceReadingsStore store, CancellationToken ct)
    {
        var effectiveLimit = Math.Clamp(limit ?? 100, 1, 1000);
        var recent = await store.GetRecentAsync(deviceId, effectiveLimit, ct);
        return Results.Ok(recent);
    }

    public static async Task<IResult> GetDeviceAlerts(
        string deviceId, int? limit, IDeviceAlertsStore store, CancellationToken ct)
    {
        var effectiveLimit = Math.Clamp(limit ?? 50, 1, 500);
        var alerts = await store.ListAlertsForDeviceAsync(deviceId, effectiveLimit, ct);
        return Results.Ok(alerts);
    }

    public static async Task<IResult> ListRecentAlerts(int? limit, IDeviceAlertsStore store, CancellationToken ct)
    {
        var effectiveLimit = Math.Clamp(limit ?? 50, 1, 500);
        var alerts = await store.ListRecentAlertsAsync(effectiveLimit, ct);
        return Results.Ok(alerts);
    }
}
