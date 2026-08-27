using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using ProcessingApi.Contracts;

namespace ProcessingApi.Storage;

/// <summary>
/// Alerts keyed on (device_id, raised_at#alert_id). ListRecentAlertsAsync scans
/// the whole table -- acceptable at demo scale, documented as a limitation in
/// docs/data-model.md; a production system would add a GSI on a bucketed
/// constant partition (e.g. per-day) to make "recent alerts across all
/// devices" an efficient Query instead of a Scan.
/// </summary>
public sealed class DynamoDbDeviceAlertsStore : IDeviceAlertsStore
{
    private const string DeviceIdAttr = "device_id";
    private const string SortKeyAttr = "raised_at_alert_id";

    private readonly IAmazonDynamoDB _client;
    private readonly string _tableName;

    public DynamoDbDeviceAlertsStore(IAmazonDynamoDB client, string tableName)
    {
        _client = client;
        _tableName = tableName;
    }

    public async Task SaveAlertAsync(DeviceAlert alert, CancellationToken cancellationToken)
    {
        var item = new Dictionary<string, AttributeValue>
        {
            [DeviceIdAttr] = new AttributeValue { S = alert.DeviceId },
            [SortKeyAttr] = new AttributeValue { S = $"{alert.RaisedAt:o}#{alert.AlertId}" },
            ["alert_id"] = new AttributeValue { S = alert.AlertId },
            ["raised_at"] = new AttributeValue { S = alert.RaisedAt.ToString("o") },
            ["severity"] = new AttributeValue { S = alert.Severity },
            ["rule"] = new AttributeValue { S = alert.Rule },
            ["metric"] = new AttributeValue { S = alert.Metric },
            ["value"] = new AttributeValue { N = alert.Value.ToString("R") },
            ["threshold"] = new AttributeValue { N = alert.Threshold.ToString("R") },
        };

        await _client.PutItemAsync(new PutItemRequest
        {
            TableName = _tableName,
            Item = item,
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<DeviceAlert>> ListAlertsForDeviceAsync(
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

        return response.Items.Select(ToDeviceAlert).ToList();
    }

    public async Task<IReadOnlyList<DeviceAlert>> ListRecentAlertsAsync(int limit, CancellationToken cancellationToken)
    {
        var response = await _client.ScanAsync(new ScanRequest
        {
            TableName = _tableName,
            Limit = limit,
        }, cancellationToken);

        return response.Items
            .Select(ToDeviceAlert)
            .OrderByDescending(alert => alert.RaisedAt)
            .Take(limit)
            .ToList();
    }

    private static DeviceAlert ToDeviceAlert(Dictionary<string, AttributeValue> item)
    {
        return new DeviceAlert(
            SchemaVersion: "1.0",
            AlertId: item["alert_id"].S,
            DeviceId: item[DeviceIdAttr].S,
            RaisedAt: DateTimeOffset.Parse(item["raised_at"].S),
            Severity: item["severity"].S,
            Rule: item["rule"].S,
            Metric: item["metric"].S,
            Value: double.Parse(item["value"].N),
            Threshold: double.Parse(item["threshold"].N),
            ResolvedAt: null);
    }
}
