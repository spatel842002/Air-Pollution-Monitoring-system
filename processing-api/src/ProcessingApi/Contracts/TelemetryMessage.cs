using System.Text.Json.Serialization;

namespace ProcessingApi.Contracts;

/// <summary>
/// Mirrors contracts/schemas/telemetry.schema.json. Kept in sync by hand since
/// this is the only C# consumer; see docs/data-model.md for the source of truth.
/// </summary>
public sealed record TelemetryMessage(
    [property: JsonPropertyName("schema_version")] string SchemaVersion,
    [property: JsonPropertyName("device_id")] string DeviceId,
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp,
    [property: JsonPropertyName("sequence")] long Sequence,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("readings")] TelemetryReadings Readings
);

public sealed record TelemetryReadings(
    [property: JsonPropertyName("co_ppm")] double CoPpm,
    [property: JsonPropertyName("air_quality_index_raw")] double AirQualityIndexRaw,
    [property: JsonPropertyName("rs_ro_ratio_co")] double RsRoRatioCo,
    [property: JsonPropertyName("rs_ro_ratio_air_quality")] double RsRoRatioAirQuality,
    [property: JsonPropertyName("temperature_celsius")] double? TemperatureCelsius,
    [property: JsonPropertyName("humidity_percent")] double? HumidityPercent
);
