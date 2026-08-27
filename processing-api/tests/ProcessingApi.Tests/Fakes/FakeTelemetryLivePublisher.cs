using ProcessingApi.Contracts;
using ProcessingApi.Live;

namespace ProcessingApi.Tests.Fakes;

public sealed class FakeTelemetryLivePublisher : ITelemetryLivePublisher
{
    private readonly List<TelemetryMessage> _published = new();

    public IReadOnlyList<TelemetryMessage> Published => _published;

    public Task PublishAsync(TelemetryMessage message)
    {
        _published.Add(message);
        return Task.CompletedTask;
    }
}
