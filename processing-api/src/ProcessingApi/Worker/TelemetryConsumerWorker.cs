using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;
using ProcessingApi.Contracts;
using ProcessingApi.Options;

namespace ProcessingApi.Worker;

/// <summary>
/// Long-polls the telemetry SQS queue and hands each message to
/// TelemetryProcessor. A message is only deleted (acked) after processing
/// succeeds; on failure it is left in the queue and becomes visible again
/// after the visibility timeout, so a transient failure gets retried
/// automatically. A message that keeps failing is moved to the queue's DLQ by
/// SQS itself once its receive count exceeds the redrive policy's
/// maxReceiveCount (see infra/terraform and scripts/bootstrap_local_infra.py
/// for how the queue + DLQ + redrive policy are provisioned).
/// </summary>
public sealed class TelemetryConsumerWorker : BackgroundService
{
    private readonly IAmazonSQS _sqsClient;
    private readonly TelemetryProcessor _processor;
    private readonly ProcessingOptions _options;
    private readonly ILogger<TelemetryConsumerWorker> _logger;

    public TelemetryConsumerWorker(
        IAmazonSQS sqsClient,
        TelemetryProcessor processor,
        ProcessingOptions options,
        ILogger<TelemetryConsumerWorker> logger)
    {
        _sqsClient = sqsClient;
        _processor = processor;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            ReceiveMessageResponse response;
            try
            {
                response = await _sqsClient.ReceiveMessageAsync(new ReceiveMessageRequest
                {
                    QueueUrl = _options.TelemetryQueueUrl,
                    MaxNumberOfMessages = _options.SqsMaxMessagesPerPoll,
                    WaitTimeSeconds = _options.SqsPollWaitTimeSeconds,
                }, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to poll the telemetry queue; retrying after a short delay");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                continue;
            }

            foreach (var sqsMessage in response.Messages)
            {
                await HandleMessageAsync(sqsMessage, stoppingToken);
            }
        }
    }

    private async Task HandleMessageAsync(Message sqsMessage, CancellationToken stoppingToken)
    {
        TelemetryMessage? telemetry;
        try
        {
            telemetry = JsonSerializer.Deserialize<TelemetryMessage>(sqsMessage.Body);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Discarding unparseable telemetry message {MessageId}", sqsMessage.MessageId);
            await DeleteAsync(sqsMessage, stoppingToken);
            return;
        }

        if (telemetry is null)
        {
            _logger.LogWarning("Discarding null telemetry message {MessageId}", sqsMessage.MessageId);
            await DeleteAsync(sqsMessage, stoppingToken);
            return;
        }

        try
        {
            await _processor.ProcessAsync(telemetry, stoppingToken);
            await DeleteAsync(sqsMessage, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to process telemetry message {MessageId} for device {DeviceId}; leaving it for retry/DLQ",
                sqsMessage.MessageId,
                telemetry.DeviceId);
        }
    }

    private async Task DeleteAsync(Message sqsMessage, CancellationToken stoppingToken)
    {
        await _sqsClient.DeleteMessageAsync(new DeleteMessageRequest
        {
            QueueUrl = _options.TelemetryQueueUrl,
            ReceiptHandle = sqsMessage.ReceiptHandle,
        }, stoppingToken);
    }
}
