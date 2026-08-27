using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using ProcessingApi.Contracts;

namespace ProcessingApi.Storage;

/// <summary>
/// Stores current + recent device state in a single DynamoDB table keyed on
/// (device_id, timestamp). "Latest" and "recent" are both served by the same
/// Query with ScanIndexForward=false, so there is no separate "current state"
/// table to keep in sync.
///
/// ListKnownDeviceIdsAsync does a table Scan projecting device_id only. That
/// is fine at this project's demo scale (a handful of simulated/real devices)
/// but does not scale to a large fleet -- see docs/data-model.md for the
/// documented limitation and the GSI-based approach a production system
/// would use instead.
/// </summary>
public sealed class DynamoDbDeviceReadingsStore : IDeviceReadingsStore
{
    private const string DeviceIdAttr = "device_id";
    private const string TimestampAttr = "timestamp";

    private readonly IAmazonDynamoDB _client;
    private readonly string _tableName;

    public DynamoDbDeviceReadingsStore(IAmazonDynamoDB client, string tableName)
    {
        _client = client;
        _tableName = tableName;
    }

    public async Task SaveReadingAsync(TelemetryMessage message, CancellationToken cancellationToken)
    {
        var item = new Dictionary<string, AttributeValue>
        {
            [DeviceIdAttr] = new AttributeValue { S = message.DeviceId },
            [TimestampAttr] = new AttributeValue { S = message.Timestamp.ToString("o") },
            ["sequence"] = new AttributeValue { N = message.Sequence.ToString() },
            ["source"] = new AttributeValue { S = message.Source },
            ["co_ppm"] = new AttributeValue { N = message.Readings.CoPpm.ToString("R") },
            ["air_quality_index_raw"] = new AttributeValue { N = message.Readings.AirQualityIndexRaw.ToString("R") },
            ["rs_ro_ratio_co"] = new AttributeValue { N = message.Readings.RsRoRatioCo.ToString("R") },
            ["rs_ro_ratio_air_quality"] = new AttributeValue { N = message.Readings.RsRoRatioAirQuality.ToString("R") },
        };

        await _client.PutItemAsync(new PutItemRequest
        {
            TableName = _tableName,
            Item = item,
        }, cancellationToken);
    }

    public async Task<TelemetryMessage?> GetLatestAsync(string deviceId, CancellationToken cancellationToken)
    {
        var recent = await GetRecentAsync(deviceId, limit: 1, cancellationToken);
        return recent.Count > 0 ? recent[0] : null;
    }

    public async Task<IReadOnlyList<TelemetryMessage>> GetRecentAsync(
        string deviceId, int limit, CancellationToken cancellationToken)
    {
        var response = await _client.QueryAsync(new QueryRequest
        {
            TableName = _tableName,
            KeyConditionExpression = "#device_id = :device_id",
            ExpressionAttributeNames = new Dictionary<string, string> { ["#device_id"] = DeviceIdAttr },
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>
            {
                [":device_id"] = new AttributeValue { S = deviceId },
            },
            ScanIndexForward = false,
            Limit = limit,
        }, cancellationToken);

        return response.Items.Select(ToTelemetryMessage).ToList();
    }

    public async Task<IReadOnlyList<string>> ListKnownDeviceIdsAsync(CancellationToken cancellationToken)
    {
        var deviceIds = new HashSet<string>();
        Dictionary<string, AttributeValue>? lastEvaluatedKey = null;

        do
        {
            var response = await _client.ScanAsync(new ScanRequest
            {
                TableName = _tableName,
                ProjectionExpression = "#device_id",
                ExpressionAttributeNames = new Dictionary<string, string> { ["#device_id"] = DeviceIdAttr },
                ExclusiveStartKey = lastEvaluatedKey,
            }, cancellationToken);

            foreach (var item in response.Items)
            {
                deviceIds.Add(item[DeviceIdAttr].S);
            }

            lastEvaluatedKey = response.LastEvaluatedKey?.Count > 0 ? response.LastEvaluatedKey : null;
        } while (lastEvaluatedKey is not null);

        return deviceIds.OrderBy(id => id, StringComparer.Ordinal).ToList();
    }

    private static TelemetryMessage ToTelemetryMessage(Dictionary<string, AttributeValue> item)
    {
        return new TelemetryMessage(
            SchemaVersion: "1.0",
            DeviceId: item[DeviceIdAttr].S,
            Timestamp: DateTimeOffset.Parse(item[TimestampAttr].S),
            Sequence: long.Parse(item["sequence"].N),
            Source: item["source"].S,
            Readings: new TelemetryReadings(
                CoPpm: double.Parse(item["co_ppm"].N),
                AirQualityIndexRaw: double.Parse(item["air_quality_index_raw"].N),
                RsRoRatioCo: double.Parse(item["rs_ro_ratio_co"].N),
                RsRoRatioAirQuality: double.Parse(item["rs_ro_ratio_air_quality"].N),
                TemperatureCelsius: null,
                HumidityPercent: null));
    }
}
