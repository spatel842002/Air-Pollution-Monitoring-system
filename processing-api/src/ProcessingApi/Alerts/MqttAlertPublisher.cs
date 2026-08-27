using System.Text.Json;
using MQTTnet;
using ProcessingApi.Contracts;
using ProcessingApi.Options;

namespace ProcessingApi.Alerts;

/// <summary>
/// Publishes DeviceAlert messages to devices/{device_id}/alerts, the same
/// topic taxonomy device-agent and ingestion-service use for telemetry and
/// commands -- see docs/mqtt-topics.md.
/// </summary>
public sealed class MqttAlertPublisher : IAlertPublisher, IAsyncDisposable
{
    private readonly ProcessingOptions _options;
    private readonly IMqttClient _client;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private bool _connected;

    public MqttAlertPublisher(ProcessingOptions options)
    {
        _options = options;
        _client = new MqttClientFactory().CreateMqttClient();
    }

    public async Task PublishAsync(DeviceAlert alert, CancellationToken cancellationToken)
    {
        await EnsureConnectedAsync(cancellationToken);

        var topic = $"devices/{alert.DeviceId}/alerts";
        var payload = JsonSerializer.SerializeToUtf8Bytes(alert);

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();

        await _client.PublishAsync(message, cancellationToken);
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_connected && _client.IsConnected)
        {
            return;
        }

        await _connectLock.WaitAsync(cancellationToken);
        try
        {
            if (_client.IsConnected)
            {
                _connected = true;
                return;
            }

            var optionsBuilder = new MqttClientOptionsBuilder()
                .WithTcpServer(_options.MqttHost, _options.MqttPort)
                .WithClientId("processing-api-alert-publisher");

            if (_options.MqttUsername is not null)
            {
                optionsBuilder = optionsBuilder.WithCredentials(_options.MqttUsername, _options.MqttPassword);
            }
            if (_options.MqttTls)
            {
                optionsBuilder = optionsBuilder.WithTlsOptions(tls => tls.UseTls());
            }

            await _client.ConnectAsync(optionsBuilder.Build(), cancellationToken);
            _connected = true;
        }
        finally
        {
            _connectLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_client.IsConnected)
        {
            await _client.DisconnectAsync();
        }
        _client.Dispose();
    }
}
