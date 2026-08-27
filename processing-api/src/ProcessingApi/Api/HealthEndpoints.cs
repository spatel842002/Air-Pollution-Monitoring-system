using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using ProcessingApi.Options;
using StackExchange.Redis;

namespace ProcessingApi.Api;

/// <summary>
/// /healthz is a pure liveness check (process is up, no dependency calls).
/// /readyz actually pings every external dependency the API relies on with a
/// short timeout, and returns 503 with per-dependency detail if any is down
/// -- see docs/observability.md and docs/runbook.md for how these are used.
/// </summary>
public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));

        app.MapGet("/readyz", async (
            IAmazonDynamoDB dynamoDb,
            IAmazonSQS sqs,
            IConnectionMultiplexer redis,
            ProcessingOptions options,
            CancellationToken ct) =>
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

            var checks = new Dictionary<string, bool>();

            checks["dynamodb"] = await CheckAsync(async () =>
                await dynamoDb.DescribeTableAsync(
                    new DescribeTableRequest { TableName = options.DynamoDbReadingsTable }, timeoutCts.Token));

            checks["sqs"] = await CheckAsync(async () =>
                await sqs.GetQueueAttributesAsync(
                    new GetQueueAttributesRequest { QueueUrl = options.TelemetryQueueUrl }, timeoutCts.Token));

            checks["redis"] = await CheckAsync(async () =>
                await redis.GetDatabase().PingAsync());

            var allHealthy = checks.Values.All(healthy => healthy);
            return allHealthy
                ? Results.Ok(new { status = "ready", checks })
                : Results.Json(new { status = "not_ready", checks }, statusCode: StatusCodes.Status503ServiceUnavailable);
        });
    }

    private static async Task<bool> CheckAsync(Func<Task> probe)
    {
        try
        {
            await probe();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
