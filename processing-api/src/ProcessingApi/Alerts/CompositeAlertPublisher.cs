using ProcessingApi.Contracts;

namespace ProcessingApi.Alerts;

/// <summary>Fans an alert out to every registered publisher (MQTT + Redis).</summary>
public sealed class CompositeAlertPublisher : IAlertPublisher
{
    private readonly IReadOnlyList<IAlertPublisher> _publishers;
    private readonly ILogger<CompositeAlertPublisher> _logger;

    public CompositeAlertPublisher(IEnumerable<IAlertPublisher> publishers, ILogger<CompositeAlertPublisher> logger)
    {
        _publishers = publishers.ToList();
        _logger = logger;
    }

    public async Task PublishAsync(DeviceAlert alert, CancellationToken cancellationToken)
    {
        foreach (var publisher in _publishers)
        {
            try
            {
                await publisher.PublishAsync(alert, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to publish alert {AlertId} via {Publisher}",
                    alert.AlertId,
                    publisher.GetType().Name);
            }
        }
    }
}
