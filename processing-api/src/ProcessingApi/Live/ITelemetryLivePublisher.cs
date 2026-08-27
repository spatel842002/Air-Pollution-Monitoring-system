using ProcessingApi.Contracts;

namespace ProcessingApi.Live;

public interface ITelemetryLivePublisher
{
    Task PublishAsync(TelemetryMessage message);
}
