using ProcessingApi.Contracts;

namespace ProcessingApi.Storage;

public interface IDeviceAlertsStore
{
    Task SaveAlertAsync(DeviceAlert alert, CancellationToken cancellationToken);

    Task<IReadOnlyList<DeviceAlert>> ListRecentAlertsAsync(int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<DeviceAlert>> ListAlertsForDeviceAsync(
        string deviceId, int limit, CancellationToken cancellationToken);
}
