using ProcessingApi.Alerts;
using ProcessingApi.Contracts;

namespace ProcessingApi.Tests.Fakes;

public sealed class FakeAlertPublisher : IAlertPublisher
{
    private readonly List<DeviceAlert> _published = new();

    public IReadOnlyList<DeviceAlert> Published => _published;

    public Task PublishAsync(DeviceAlert alert, CancellationToken cancellationToken)
    {
        _published.Add(alert);
        return Task.CompletedTask;
    }
}
