using ProcessingApi.Domain;
using ProcessingApi.Storage;
using ProcessingApi.Tests.Fakes;
using ProcessingApi.Worker;
using Shouldly;
using Xunit;

namespace ProcessingApi.Tests.Worker;

public class TelemetryProcessorTests
{
    private static TelemetryProcessor BuildProcessor(
        FakeDeviceReadingsStore readingsStore,
        FakeDeviceAlertsStore alertsStore,
        FakeAlertPublisher alertPublisher,
        FakeTelemetryLivePublisher livePublisher,
        HistoricalBatchBuffer? buffer = null)
    {
        return new TelemetryProcessor(
            readingsStore,
            alertsStore,
            buffer ?? new HistoricalBatchBuffer(),
            new AlertEvaluator(TestFixtures.Options()),
            alertPublisher,
            livePublisher,
            TestFixtures.Logger<TelemetryProcessor>());
    }

    [Fact]
    public async Task Clean_reading_is_saved_but_raises_no_alert()
    {
        var readingsStore = new FakeDeviceReadingsStore();
        var alertsStore = new FakeDeviceAlertsStore();
        var alertPublisher = new FakeAlertPublisher();
        var livePublisher = new FakeTelemetryLivePublisher();
        var processor = BuildProcessor(readingsStore, alertsStore, alertPublisher, livePublisher);

        var message = TestFixtures.Telemetry(coPpm: 1.0, airQualityIndexRaw: 20.0);
        await processor.ProcessAsync(message, CancellationToken.None);

        readingsStore.Saved.Count.ShouldBe(1);
        readingsStore.Saved[0].ShouldBe(message);
        alertsStore.Saved.ShouldBeEmpty();
        alertPublisher.Published.ShouldBeEmpty();
        livePublisher.Published.Count.ShouldBe(1);
        livePublisher.Published[0].ShouldBe(message);
    }

    [Fact]
    public async Task High_reading_is_saved_and_raises_an_alert()
    {
        var readingsStore = new FakeDeviceReadingsStore();
        var alertsStore = new FakeDeviceAlertsStore();
        var alertPublisher = new FakeAlertPublisher();
        var livePublisher = new FakeTelemetryLivePublisher();
        var processor = BuildProcessor(readingsStore, alertsStore, alertPublisher, livePublisher);

        var message = TestFixtures.Telemetry(coPpm: 40.0);
        await processor.ProcessAsync(message, CancellationToken.None);

        alertsStore.Saved.Count.ShouldBe(1);
        alertsStore.Saved[0].DeviceId.ShouldBe(message.DeviceId);
        alertsStore.Saved[0].Severity.ShouldBe("critical");
        alertPublisher.Published.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Reading_is_enqueued_for_the_historical_batch()
    {
        var buffer = new HistoricalBatchBuffer();
        var processor = BuildProcessor(
            new FakeDeviceReadingsStore(),
            new FakeDeviceAlertsStore(),
            new FakeAlertPublisher(),
            new FakeTelemetryLivePublisher(),
            buffer);

        await processor.ProcessAsync(TestFixtures.Telemetry(), CancellationToken.None);

        buffer.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Two_metrics_over_threshold_raise_two_separate_alerts()
    {
        var alertsStore = new FakeDeviceAlertsStore();
        var alertPublisher = new FakeAlertPublisher();
        var processor = BuildProcessor(
            new FakeDeviceReadingsStore(),
            alertsStore,
            alertPublisher,
            new FakeTelemetryLivePublisher());

        var message = TestFixtures.Telemetry(coPpm: 40.0, airQualityIndexRaw: 250.0);
        await processor.ProcessAsync(message, CancellationToken.None);

        alertsStore.Saved.Count.ShouldBe(2);
        alertPublisher.Published.Count.ShouldBe(2);
    }
}
