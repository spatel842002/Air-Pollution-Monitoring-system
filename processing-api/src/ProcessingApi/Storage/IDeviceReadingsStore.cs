using ProcessingApi.Contracts;

namespace ProcessingApi.Storage;

public interface IDeviceReadingsStore
{
    Task SaveReadingAsync(TelemetryMessage message, CancellationToken cancellationToken);

    Task<TelemetryMessage?> GetLatestAsync(string deviceId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TelemetryMessage>> GetRecentAsync(
        string deviceId, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ListKnownDeviceIdsAsync(CancellationToken cancellationToken);
}
