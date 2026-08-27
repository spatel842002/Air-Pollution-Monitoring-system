using Microsoft.Extensions.Logging.Abstractions;
using ProcessingApi.Contracts;
using ProcessingApi.Options;

namespace ProcessingApi.Tests;

public static class TestFixtures
{
    public static TelemetryMessage Telemetry(
        string deviceId = "sim-001",
        long sequence = 1,
        double coPpm = 1.2,
        double airQualityIndexRaw = 45.0) =>
        new(
            SchemaVersion: "1.0",
            DeviceId: deviceId,
            Timestamp: DateTimeOffset.UtcNow,
            Sequence: sequence,
            Source: "simulator",
            Readings: new TelemetryReadings(
                CoPpm: coPpm,
                AirQualityIndexRaw: airQualityIndexRaw,
                RsRoRatioCo: 1.5,
                RsRoRatioAirQuality: 1.1,
                TemperatureCelsius: null,
                HumidityPercent: null));

    public static ProcessingOptions Options() => new()
    {
        MqttHost = "localhost",
        MqttPort = 1883,
        MqttTls = false,
        AwsRegion = "us-east-1",
        TelemetryQueueUrl = "http://localhost:4566/000000000000/telemetry",
        DynamoDbReadingsTable = "device_readings",
        DynamoDbAlertsTable = "device_alerts",
        S3HistoricalBucket = "apms-historical-telemetry",
        RedisConnectionString = "localhost:6379",
        AlertCoPpmWarning = 9.0,
        AlertCoPpmCritical = 35.0,
        AlertAirQualityWarning = 200.0,
        AlertAirQualityCritical = 400.0,
    };

    public static NullLogger<T> Logger<T>() => NullLogger<T>.Instance;
}
