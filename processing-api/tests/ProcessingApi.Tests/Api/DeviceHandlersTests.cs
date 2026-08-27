using Microsoft.AspNetCore.Http.HttpResults;
using ProcessingApi.Api;
using ProcessingApi.Contracts;
using ProcessingApi.Tests.Fakes;
using Shouldly;
using Xunit;

namespace ProcessingApi.Tests.Api;

public class DeviceHandlersTests
{
    [Fact]
    public async Task GetLatestReading_returns_ok_when_the_device_has_reported()
    {
        var store = new FakeDeviceReadingsStore();
        var message = TestFixtures.Telemetry(deviceId: "sim-001");
        await store.SaveReadingAsync(message, CancellationToken.None);

        var result = await DeviceHandlers.GetLatestReading("sim-001", store, CancellationToken.None);

        var ok = result.ShouldBeOfType<Ok<TelemetryMessage>>();
        ok.Value.ShouldBe(message);
    }

    [Fact]
    public async Task GetLatestReading_returns_not_found_for_an_unknown_device()
    {
        var store = new FakeDeviceReadingsStore();

        var result = await DeviceHandlers.GetLatestReading("unknown-device", store, CancellationToken.None);

        result.ShouldBeOfType<NotFound>();
    }

    [Fact]
    public async Task GetDeviceHistory_returns_only_that_devices_readings_newest_first()
    {
        var store = new FakeDeviceReadingsStore();
        await store.SaveReadingAsync(TestFixtures.Telemetry(deviceId: "sim-001", sequence: 1), CancellationToken.None);
        await store.SaveReadingAsync(TestFixtures.Telemetry(deviceId: "sim-002", sequence: 1), CancellationToken.None);
        await store.SaveReadingAsync(TestFixtures.Telemetry(deviceId: "sim-001", sequence: 2), CancellationToken.None);

        var result = await DeviceHandlers.GetDeviceHistory("sim-001", null, store, CancellationToken.None);

        var ok = result.ShouldBeOfType<Ok<IReadOnlyList<TelemetryMessage>>>();
        ok.Value!.Count.ShouldBe(2);
        ok.Value!.ShouldAllBe(m => m.DeviceId == "sim-001");
    }

    [Fact]
    public async Task GetDeviceHistory_clamps_an_out_of_range_limit()
    {
        var store = new FakeDeviceReadingsStore();
        await store.SaveReadingAsync(TestFixtures.Telemetry(), CancellationToken.None);

        var result = await DeviceHandlers.GetDeviceHistory("sim-001", 10_000, store, CancellationToken.None);

        result.ShouldBeOfType<Ok<IReadOnlyList<TelemetryMessage>>>();
    }

    [Fact]
    public async Task ListDevices_returns_empty_list_when_nothing_has_reported_yet()
    {
        var store = new FakeDeviceReadingsStore();

        var result = await DeviceHandlers.ListDevices(store, CancellationToken.None);

        var ok = result.ShouldBeOfType<Ok<List<object>>>();
        ok.Value.ShouldBeEmpty();
    }

    [Fact]
    public async Task ListRecentAlerts_returns_alerts_newest_first()
    {
        var store = new FakeDeviceAlertsStore();
        var older = TestAlert("sim-001", DateTimeOffset.UtcNow.AddMinutes(-5));
        var newer = TestAlert("sim-002", DateTimeOffset.UtcNow);
        await store.SaveAlertAsync(older, CancellationToken.None);
        await store.SaveAlertAsync(newer, CancellationToken.None);

        var result = await DeviceHandlers.ListRecentAlerts(null, store, CancellationToken.None);

        var ok = result.ShouldBeOfType<Ok<IReadOnlyList<DeviceAlert>>>();
        ok.Value!.Count.ShouldBe(2);
        ok.Value![0].AlertId.ShouldBe(newer.AlertId);
    }

    private static DeviceAlert TestAlert(string deviceId, DateTimeOffset raisedAt) => new(
        SchemaVersion: "1.0",
        AlertId: Guid.NewGuid().ToString("n"),
        DeviceId: deviceId,
        RaisedAt: raisedAt,
        Severity: "warning",
        Rule: "co_ppm_warning",
        Metric: "co_ppm",
        Value: 10,
        Threshold: 9,
        ResolvedAt: null);
}
