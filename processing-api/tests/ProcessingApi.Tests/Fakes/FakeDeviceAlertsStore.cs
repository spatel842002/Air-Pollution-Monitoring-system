using ProcessingApi.Contracts;
using ProcessingApi.Storage;

namespace ProcessingApi.Tests.Fakes;

public sealed class FakeDeviceAlertsStore : IDeviceAlertsStore
{
    private readonly List<DeviceAlert> _saved = new();

    public IReadOnlyList<DeviceAlert> Saved => _saved;

    public Task SaveAlertAsync(DeviceAlert alert, CancellationToken cancellationToken)
    {
        _saved.Add(alert);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DeviceAlert>> ListRecentAlertsAsync(int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<DeviceAlert> recent = _saved.OrderByDescending(a => a.RaisedAt).Take(limit).ToList();
        return Task.FromResult(recent);
    }

    public Task<IReadOnlyList<DeviceAlert>> ListAlertsForDeviceAsync(
        string deviceId, int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<DeviceAlert> recent = _saved
            .Where(a => a.DeviceId == deviceId)
            .OrderByDescending(a => a.RaisedAt)
            .Take(limit)
            .ToList();
        return Task.FromResult(recent);
    }
}
