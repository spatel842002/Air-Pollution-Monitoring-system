namespace ProcessingApi.Options;

/// <summary>
/// Every setting the service needs, bound from environment variables (see
/// docs/environment-variables.md and the root .env.example). Values are
/// validated at startup via Program.cs's ValidateProcessingOptions call so
/// misconfiguration fails fast with an actionable message instead of an
/// obscure runtime error later.
/// </summary>
public sealed class ProcessingOptions
{
    public required string MqttHost { get; init; }
    public required int MqttPort { get; init; }
    public string? MqttUsername { get; init; }
    public string? MqttPassword { get; init; }
    public bool MqttTls { get; init; }

    public required string AwsRegion { get; init; }
    public string? AwsAccessKeyId { get; init; }
    public string? AwsSecretAccessKey { get; init; }

    public string? SqsEndpointUrl { get; init; }
    public required string TelemetryQueueUrl { get; init; }
    public int SqsPollWaitTimeSeconds { get; init; } = 10;
    public int SqsMaxMessagesPerPoll { get; init; } = 10;

    public string? DynamoDbEndpointUrl { get; init; }
    public required string DynamoDbReadingsTable { get; init; }
    public required string DynamoDbAlertsTable { get; init; }
    public int RecentReadingsRetained { get; init; } = 500;

    public string? S3EndpointUrl { get; init; }
    public bool S3ForcePathStyle { get; init; }
    public required string S3HistoricalBucket { get; init; }
    // Separate from AwsAccessKeyId/AwsSecretAccessKey: MinIO validates
    // credentials against its own MINIO_ROOT_USER/PASSWORD locally, which are
    // not the same dummy values LocalStack/DynamoDB Local accept. In
    // production (no S3EndpointUrl set) these fall back to the shared AWS
    // credentials/default credential chain like the other clients.
    public string? S3AccessKeyId { get; init; }
    public string? S3SecretAccessKey { get; init; }
    public int HistoricalBatchFlushSeconds { get; init; } = 60;
    public int HistoricalBatchMaxItems { get; init; } = 200;

    public required string RedisConnectionString { get; init; }

    public double AlertCoPpmWarning { get; init; } = 9.0;
    public double AlertCoPpmCritical { get; init; } = 35.0;
    public double AlertAirQualityWarning { get; init; } = 200.0;
    public double AlertAirQualityCritical { get; init; } = 400.0;

    public static ProcessingOptions FromConfiguration(IConfiguration configuration)
    {
        return new ProcessingOptions
        {
            MqttHost = configuration["MQTT_HOST"] ?? "localhost",
            MqttPort = int.Parse(configuration["MQTT_PORT"] ?? "1883"),
            MqttUsername = NullIfEmpty(configuration["MQTT_USERNAME"]),
            MqttPassword = NullIfEmpty(configuration["MQTT_PASSWORD"]),
            MqttTls = ParseBool(configuration["MQTT_TLS"]),

            AwsRegion = configuration["AWS_REGION"] ?? "us-east-1",
            AwsAccessKeyId = NullIfEmpty(configuration["AWS_ACCESS_KEY_ID"]),
            AwsSecretAccessKey = NullIfEmpty(configuration["AWS_SECRET_ACCESS_KEY"]),

            SqsEndpointUrl = NullIfEmpty(configuration["SQS_ENDPOINT_URL"]),
            TelemetryQueueUrl = Require(configuration, "TELEMETRY_QUEUE_URL"),
            SqsPollWaitTimeSeconds = ParseInt(configuration["SQS_POLL_WAIT_TIME_SECONDS"], 10),
            SqsMaxMessagesPerPoll = ParseInt(configuration["SQS_MAX_MESSAGES_PER_POLL"], 10),

            DynamoDbEndpointUrl = NullIfEmpty(configuration["DYNAMODB_ENDPOINT_URL"]),
            DynamoDbReadingsTable = configuration["DYNAMODB_TABLE_READINGS"] ?? "device_readings",
            DynamoDbAlertsTable = configuration["DYNAMODB_TABLE_ALERTS"] ?? "device_alerts",
            RecentReadingsRetained = ParseInt(configuration["RECENT_READINGS_RETAINED"], 500),

            S3EndpointUrl = NullIfEmpty(configuration["S3_ENDPOINT_URL"]),
            S3ForcePathStyle = ParseBool(configuration["S3_FORCE_PATH_STYLE"]),
            S3HistoricalBucket = configuration["S3_HISTORICAL_BUCKET"] ?? "apms-historical-telemetry",
            S3AccessKeyId = NullIfEmpty(configuration["S3_ACCESS_KEY_ID"]),
            S3SecretAccessKey = NullIfEmpty(configuration["S3_SECRET_ACCESS_KEY"]),
            HistoricalBatchFlushSeconds = ParseInt(configuration["HISTORICAL_BATCH_FLUSH_SECONDS"], 60),
            HistoricalBatchMaxItems = ParseInt(configuration["HISTORICAL_BATCH_MAX_ITEMS"], 200),

            RedisConnectionString = configuration["REDIS_URL"] ?? "localhost:6379",

            AlertCoPpmWarning = ParseDouble(configuration["ALERT_CO_PPM_WARNING"], 9.0),
            AlertCoPpmCritical = ParseDouble(configuration["ALERT_CO_PPM_CRITICAL"], 35.0),
            AlertAirQualityWarning = ParseDouble(configuration["ALERT_AIR_QUALITY_WARNING"], 200.0),
            AlertAirQualityCritical = ParseDouble(configuration["ALERT_AIR_QUALITY_CRITICAL"], 400.0),
        };
    }

    private static string Require(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Missing required environment variable: {key}. See docs/environment-variables.md.");
        }
        return value;
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static bool ParseBool(string? value) =>
        !string.IsNullOrWhiteSpace(value) && string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static int ParseInt(string? value, int fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : int.Parse(value);

    private static double ParseDouble(string? value, double fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : double.Parse(value);
}
