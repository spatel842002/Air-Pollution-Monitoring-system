using ProcessingApi.Alerts;
using ProcessingApi.Contracts;
using ProcessingApi.Domain;
using ProcessingApi.Live;
using ProcessingApi.Storage;

namespace ProcessingApi.Worker;

/// <summary>
/// One message's worth of work: persist current/recent state, buffer it for
/// the next historical S3 batch, evaluate alert rules, and publish anything
/// that fires + a live-update event. Kept independent of the SQS transport so
/// it can be unit tested with in-memory fakes for every dependency.
/// </summary>
public sealed class TelemetryProcessor
{
    private readonly IDeviceReadingsStore _readingsStore;
    private readonly IDeviceAlertsStore _alertsStore;
    private readonly HistoricalBatchBuffer _historicalBuffer;
    private readonly AlertEvaluator _alertEvaluator;
    private readonly IAlertPublisher _alertPublisher;
    private readonly ITelemetryLivePublisher _livePublisher;
    private readonly ILogger<TelemetryProcessor> _logger;

    public TelemetryProcessor(
        IDeviceReadingsStore readingsStore,
        IDeviceAlertsStore alertsStore,
        HistoricalBatchBuffer historicalBuffer,
        AlertEvaluator alertEvaluator,
        IAlertPublisher alertPublisher,
        ITelemetryLivePublisher livePublisher,
        ILogger<TelemetryProcessor> logger)
    {
        _readingsStore = readingsStore;
        _alertsStore = alertsStore;
        _historicalBuffer = historicalBuffer;
        _alertEvaluator = alertEvaluator;
        _alertPublisher = alertPublisher;
        _livePublisher = livePublisher;
        _logger = logger;
    }

    public async Task ProcessAsync(TelemetryMessage message, CancellationToken cancellationToken)
    {
        await _readingsStore.SaveReadingAsync(message, cancellationToken);
        _historicalBuffer.Enqueue(message);
        await _livePublisher.PublishAsync(message);

        var raisedAlerts = _alertEvaluator.Evaluate(message);
        foreach (var raised in raisedAlerts)
        {
            var alert = new DeviceAlert(
                SchemaVersion: "1.0",
                AlertId: Guid.NewGuid().ToString("n"),
                DeviceId: message.DeviceId,
                RaisedAt: DateTimeOffset.UtcNow,
                Severity: raised.Severity,
                Rule: raised.Rule,
                Metric: raised.Metric,
                Value: raised.Value,
                Threshold: raised.Threshold,
                ResolvedAt: null);

            await _alertsStore.SaveAlertAsync(alert, cancellationToken);
            await _alertPublisher.PublishAsync(alert, cancellationToken);

            _logger.LogWarning(
                "Alert raised: device={DeviceId} rule={Rule} value={Value} threshold={Threshold}",
                alert.DeviceId,
                alert.Rule,
                alert.Value,
                alert.Threshold);
        }
    }
}
