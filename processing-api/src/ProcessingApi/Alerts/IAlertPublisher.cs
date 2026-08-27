using ProcessingApi.Contracts;

namespace ProcessingApi.Alerts;

public interface IAlertPublisher
{
    Task PublishAsync(DeviceAlert alert, CancellationToken cancellationToken);
}
