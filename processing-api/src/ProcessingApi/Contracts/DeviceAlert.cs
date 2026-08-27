using System.Text.Json.Serialization;

namespace ProcessingApi.Contracts;

/// <summary>Mirrors contracts/schemas/alert.schema.json.</summary>
public sealed record DeviceAlert(
    [property: JsonPropertyName("schema_version")] string SchemaVersion,
    [property: JsonPropertyName("alert_id")] string AlertId,
    [property: JsonPropertyName("device_id")] string DeviceId,
    [property: JsonPropertyName("raised_at")] DateTimeOffset RaisedAt,
    [property: JsonPropertyName("severity")] string Severity,
    [property: JsonPropertyName("rule")] string Rule,
    [property: JsonPropertyName("metric")] string Metric,
    [property: JsonPropertyName("value")] double Value,
    [property: JsonPropertyName("threshold")] double Threshold,
    [property: JsonPropertyName("resolved_at")] DateTimeOffset? ResolvedAt
);
