using Amazon.DynamoDBv2;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.SQS;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using ProcessingApi.Alerts;
using ProcessingApi.Api;
using ProcessingApi.Domain;
using ProcessingApi.Hubs;
using ProcessingApi.Live;
using ProcessingApi.Options;
using ProcessingApi.Storage;
using ProcessingApi.Worker;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

var options = ProcessingOptions.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(options);

// --- AWS clients (LocalStack/DynamoDB Local/MinIO in dev; real AWS in prod
// once AWS_ENDPOINT_URL-style overrides are unset -- see
// docs/environment-variables.md) ---
AWSCredentials? explicitCredentials = options.AwsAccessKeyId is not null
    ? new BasicAWSCredentials(options.AwsAccessKeyId, options.AwsSecretAccessKey)
    : null;

builder.Services.AddSingleton<IAmazonSQS>(_ =>
{
    var config = new AmazonSQSConfig { RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(options.AwsRegion) };
    if (options.SqsEndpointUrl is not null)
    {
        config.ServiceURL = options.SqsEndpointUrl;
    }
    return explicitCredentials is not null
        ? new AmazonSQSClient(explicitCredentials, config)
        : new AmazonSQSClient(config);
});

builder.Services.AddSingleton<IAmazonDynamoDB>(_ =>
{
    var config = new AmazonDynamoDBConfig { RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(options.AwsRegion) };
    if (options.DynamoDbEndpointUrl is not null)
    {
        config.ServiceURL = options.DynamoDbEndpointUrl;
    }
    return explicitCredentials is not null
        ? new AmazonDynamoDBClient(explicitCredentials, config)
        : new AmazonDynamoDBClient(config);
});

AWSCredentials? s3Credentials = options.S3AccessKeyId is not null
    ? new BasicAWSCredentials(options.S3AccessKeyId, options.S3SecretAccessKey)
    : explicitCredentials;

builder.Services.AddSingleton<IAmazonS3>(_ =>
{
    var config = new AmazonS3Config
    {
        RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(options.AwsRegion),
        ForcePathStyle = options.S3ForcePathStyle,
    };
    if (options.S3EndpointUrl is not null)
    {
        config.ServiceURL = options.S3EndpointUrl;
    }
    return s3Credentials is not null
        ? new AmazonS3Client(s3Credentials, config)
        : new AmazonS3Client(config);
});

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(options.RedisConnectionString));

// --- Domain / storage / alerts / live-update wiring ---
builder.Services.AddSingleton<IDeviceReadingsStore>(sp =>
    new DynamoDbDeviceReadingsStore(sp.GetRequiredService<IAmazonDynamoDB>(), options.DynamoDbReadingsTable));
builder.Services.AddSingleton<IDeviceAlertsStore>(sp =>
    new DynamoDbDeviceAlertsStore(sp.GetRequiredService<IAmazonDynamoDB>(), options.DynamoDbAlertsTable));
builder.Services.AddSingleton<IHistoricalStore>(sp =>
    new S3HistoricalStore(sp.GetRequiredService<IAmazonS3>(), options.S3HistoricalBucket));
builder.Services.AddSingleton<HistoricalBatchBuffer>();
builder.Services.AddSingleton<AlertEvaluator>();
builder.Services.AddSingleton<ITelemetryLivePublisher, TelemetryLivePublisher>();

// MqttAlertPublisher/RedisAlertPublisher are registered under their own
// concrete types, NOT as IAlertPublisher -- CompositeAlertPublisher is the
// only IAlertPublisher registration. (Registering it as IAlertPublisher too
// would make its own GetServices<IAlertPublisher>() call resolve itself
// again, recursing forever during host startup.)
builder.Services.AddSingleton<MqttAlertPublisher>();
builder.Services.AddSingleton<RedisAlertPublisher>();
builder.Services.AddSingleton<IAlertPublisher>(sp => new CompositeAlertPublisher(
    new IAlertPublisher[] { sp.GetRequiredService<MqttAlertPublisher>(), sp.GetRequiredService<RedisAlertPublisher>() },
    sp.GetRequiredService<ILogger<CompositeAlertPublisher>>()));

// Singleton, not scoped: it's injected into TelemetryConsumerWorker (a
// singleton-lifetime hosted service) and holds no per-request state.
builder.Services.AddSingleton<TelemetryProcessor>();

builder.Services.AddHostedService<TelemetryConsumerWorker>();
builder.Services.AddHostedService<HistoricalBatchFlushService>();
builder.Services.AddHostedService<RedisBridgeService>();

// --- SignalR with a Redis backplane so alerts/telemetry reach every browser
// regardless of which processing-api instance produced them ---
builder.Services.AddSignalR().AddStackExchangeRedis(options.RedisConnectionString);

// --- OpenTelemetry: traces + metrics exported both as an OTLP stream (for a
// collector -> Grafana/Datadog/Azure Monitor) and scraped directly by
// Prometheus at /metrics ---
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("processing-api"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddPrometheusExporter()
        .AddOtlpExporter());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseOpenTelemetryPrometheusScrapingEndpoint();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthEndpoints();
app.MapGroup("/api").MapDeviceEndpoints();
app.MapHub<LiveUpdatesHub>("/hubs/live-updates");

app.Run();

// Exposed for WebApplicationFactory-based contract tests.
public partial class Program { }
