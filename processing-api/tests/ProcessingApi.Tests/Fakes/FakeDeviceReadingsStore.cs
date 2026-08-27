using ProcessingApi.Contracts;
using ProcessingApi.Storage;

namespace ProcessingApi.Tests.Fakes;

public sealed class FakeDeviceReadingsStore : IDeviceReadingsStore
{
    private readonly List<TelemetryMessage> _saved = new();

    public IReadOnlyList<TelemetryMessage> Saved => _saved;

    public Task SaveReadingAsync(TelemetryMessage message, CancellationToken cancellationToken)
    {
        _saved.Add(message);
        return Task.CompletedTask;
    }

    public Task<TelemetryMessage?> GetLatestAsync(string deviceId, CancellationToken cancellationToken)
    {
        var latest = _saved
            .Where(m => m.DeviceId == deviceId)
            .OrderByDescending(m => m.Timestamp)
            .FirstOrDefault();
        return Task.FromResult(latest);
    }

    public Task<IReadOnlyList<TelemetryMessage>> GetRecentAsync(
        string deviceId, int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<TelemetryMessage> recent = _saved
            .Where(m => m.DeviceId == deviceId)
            .OrderByDescending(m => m.Timestamp)
            .Take(limit)
            .ToList();
        return Task.FromResult(recent);
    }

    public Task<IReadOnlyList<string>> ListKnownDeviceIdsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<string> ids = _saved.Select(m => m.DeviceId).Distinct().OrderBy(id => id).ToList();
        return Task.FromResult(ids);
    }
}
