using ProcessingApi.Options;
using ProcessingApi.Storage;

namespace ProcessingApi.Worker;

/// <summary>
/// Periodically drains HistoricalBatchBuffer and writes it to S3/MinIO as one
/// newline-delimited-JSON object per device, so historical telemetry doesn't
/// require one S3 PUT per reading.
/// </summary>
public sealed class HistoricalBatchFlushService : BackgroundService
{
    private readonly HistoricalBatchBuffer _buffer;
    private readonly IHistoricalStore _historicalStore;
    private readonly ProcessingOptions _options;
    private readonly ILogger<HistoricalBatchFlushService> _logger;

    public HistoricalBatchFlushService(
        HistoricalBatchBuffer buffer,
        IHistoricalStore historicalStore,
        ProcessingOptions options,
        ILogger<HistoricalBatchFlushService> logger)
    {
        _buffer = buffer;
        _historicalStore = historicalStore;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(_options.HistoricalBatchFlushSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await FlushAsync(stoppingToken);
        }

        // Best-effort final flush on shutdown so nothing buffered is lost.
        await FlushAsync(CancellationToken.None);
    }

    private async Task FlushAsync(CancellationToken cancellationToken)
    {
        if (_buffer.Count == 0)
        {
            return;
        }

        var batch = _buffer.DrainAll();
        try
        {
            await _historicalStore.WriteBatchAsync(batch, cancellationToken);
            _logger.LogInformation("Flushed {Count} readings to historical storage", batch.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to flush {Count} readings to historical storage; they are lost", batch.Count);
        }
    }
}
