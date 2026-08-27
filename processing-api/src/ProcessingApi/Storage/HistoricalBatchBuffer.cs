using System.Collections.Concurrent;
using ProcessingApi.Contracts;

namespace ProcessingApi.Storage;

/// <summary>
/// Thread-safe in-memory buffer of readings awaiting a batched write to
/// S3/MinIO. Filled by TelemetryProcessor, drained by
/// Worker/HistoricalBatchFlushService on a timer.
/// </summary>
public sealed class HistoricalBatchBuffer
{
    private readonly ConcurrentQueue<TelemetryMessage> _queue = new();

    public void Enqueue(TelemetryMessage message) => _queue.Enqueue(message);

    public IReadOnlyList<TelemetryMessage> DrainAll()
    {
        var drained = new List<TelemetryMessage>();
        while (_queue.TryDequeue(out var message))
        {
            drained.Add(message);
        }
        return drained;
    }

    public int Count => _queue.Count;
}
