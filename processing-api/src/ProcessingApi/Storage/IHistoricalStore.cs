using ProcessingApi.Contracts;

namespace ProcessingApi.Storage;

public interface IHistoricalStore
{
    Task WriteBatchAsync(IReadOnlyList<TelemetryMessage> batch, CancellationToken cancellationToken);
}
