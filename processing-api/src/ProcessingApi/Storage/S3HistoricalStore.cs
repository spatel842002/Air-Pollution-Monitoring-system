using System.Text;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using ProcessingApi.Contracts;

namespace ProcessingApi.Storage;

/// <summary>
/// Writes a batch of readings as one newline-delimited-JSON object per flush,
/// partitioned by device and UTC date so a lifecycle rule can later expire old
/// partitions -- see docs/environment-variables.md and
/// docs/account-activation-checklist.md for the bucket lifecycle/CORS setup
/// this expects in production.
/// </summary>
public sealed class S3HistoricalStore : IHistoricalStore
{
    private readonly IAmazonS3 _client;
    private readonly string _bucketName;

    public S3HistoricalStore(IAmazonS3 client, string bucketName)
    {
        _client = client;
        _bucketName = bucketName;
    }

    public async Task WriteBatchAsync(IReadOnlyList<TelemetryMessage> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
        {
            return;
        }

        var byDevice = batch.GroupBy(message => message.DeviceId);
        foreach (var group in byDevice)
        {
            var deviceId = group.Key;
            var date = group.First().Timestamp.UtcDateTime.ToString("yyyy-MM-dd");
            var flushedAt = DateTimeOffset.UtcNow.ToString("yyyyMMddTHHmmssfffZ");
            var key = $"historical/{deviceId}/{date}/{flushedAt}.ndjson";

            var body = new StringBuilder();
            foreach (var message in group)
            {
                body.AppendLine(JsonSerializer.Serialize(message));
            }

            await _client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = key,
                ContentBody = body.ToString(),
                ContentType = "application/x-ndjson",
            }, cancellationToken);
        }
    }
}
