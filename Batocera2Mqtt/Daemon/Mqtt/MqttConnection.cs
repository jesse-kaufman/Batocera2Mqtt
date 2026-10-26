using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MQTTnet;

namespace Batocera2Mqtt.Daemon.Mqtt;

public sealed partial class MqttConnection : IAsyncDisposable
{
  private readonly IMqttClient _client;
  private readonly MqttOptions _config;
  private readonly string _willTopic;
  private readonly ILogger<MqttConnection> _logger;
  private readonly MqttClientOptions _options;
  private readonly SemaphoreSlim _gate = new(1, 1);
  private readonly CancellationTokenSource _shutdown = new();
  private readonly List<(string Topic, Func<string, Task> Handler)> _subscriptions = [];

  public MqttConnection(ILogger<MqttConnection> logger, MqttOptions config, string willTopic)
  {
    _logger = logger;
    _config = config;
    _willTopic = willTopic;
    _client = new MqttClientFactory().CreateMqttClient();

    _options = new MqttClientOptionsBuilder()
      .WithTcpServer(config.Host, config.Port)
      .WithCredentials(config.Username, config.Password)
      .WithClientId(config.ClientId)
      .WithWillTopic(willTopic)
      .WithWillPayload("offline")
      .WithWillRetain(true)
      .Build();

    _client.DisconnectedAsync += OnDisconnectedAsync;
  }

  /// <summary>
  /// Connects to the MQTT server if not already connected.
  /// </summary>
  /// <param name="stoppingToken">Cancellation token.</param>
  /// <exception cref="MqttConnectionRejectedException"></exception>
  private async Task EnsureConnectedAsync(CancellationToken stoppingToken)
  {
    if (_client.IsConnected)
      return;

    await _gate.WaitAsync(stoppingToken);
    try
    {
      if (_client.IsConnected)
        return;

      // A rejected connection comes back as a result code rather than an
      // exception, so it has to be checked explicitly — otherwise the failure
      // only surfaces later as a confusing "client is not connected" error.
      var result = await _client.ConnectAsync(_options, stoppingToken);

      if (result.ResultCode != MqttClientConnectResultCode.Success)
      {
        LogConnectRejected(_config.Host, result.ResultCode);
        throw new MqttConnectionRejectedException(_config.Host, result.ResultCode);
      }

      LogConnected(_config.Host);

      await _client.PublishStringAsync(
        _willTopic,
        "online",
        retain: true,
        cancellationToken: stoppingToken
      );
    }
    finally
    {
      _gate.Release();
    }
  }

  /// <summary>
  /// Subscribes to a topic and invokes the handler for each message received.
  /// </summary>
  /// <param name="topic">Topic to subscribe to.</param>
  /// <param name="handler">Handler invoked with each message payload.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  public async Task SubscribeAsync(
    string topic,
    Func<string, Task> handler,
    CancellationToken stoppingToken
  )
  {
    await EnsureConnectedAsync(stoppingToken);

    _subscriptions.Add((topic, handler));
    _client.ApplicationMessageReceivedAsync += async e =>
    {
      if (e.ApplicationMessage.Topic == topic)
        await handler(e.ApplicationMessage.ConvertPayloadToString() ?? "");
    };

    await _client.SubscribeAsync(topic, cancellationToken: stoppingToken);
    LogSubscribed(topic);
  }

  /// <summary>
  /// Reconnects with exponential backoff after an unexpected disconnect.
  /// </summary>
  /// <param name="e">Disconnect event args.</param>
  private async Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs e)
  {
    // Only reconnect when an established connection dropped; a failed connect
    // attempt raises this event too and is handled by the caller.
    if (!e.ClientWasConnected || _shutdown.IsCancellationRequested)
      return;

    LogDisconnectReason(e.Exception, _config.Host, e.Reason, e.ReasonString ?? "(none)");

    var delay = TimeSpan.FromSeconds(1);
    while (!_shutdown.IsCancellationRequested)
    {
      try
      {
        await Task.Delay(delay, _shutdown.Token);

        await _gate.WaitAsync(_shutdown.Token);
        try
        {
          if (_client.IsConnected)
            return;

          await _client.ConnectAsync(_options, _shutdown.Token);

          foreach (var (topic, _) in _subscriptions)
            await _client.SubscribeAsync(topic, cancellationToken: _shutdown.Token);

          await _client.PublishStringAsync(
            _willTopic,
            "online",
            retain: true,
            cancellationToken: _shutdown.Token
          );
        }
        finally
        {
          _gate.Release();
        }

        LogReconnected(_config.Host);

        return;
      }
      catch (OperationCanceledException)
      {
        return;
      }
      catch (ObjectDisposedException)
      {
        return;
      }
      catch (Exception ex)
      {
        LogReconnectFailed(ex, delay.TotalSeconds);
        delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, 30));
      }
    }
  }

  /// <summary>
  /// Publishes a string payload to the given topic.
  /// </summary>
  /// <param name="topic">Topic on which to publish.</param>
  /// <param name="payload">Payload to publish.</param>
  /// <param name="ct">Cancellation token/</param>
  /// <param name="retain">True to retain message, otherwise fault (default: true).</param>
  public async Task PublishAsync(
    string topic,
    string payload,
    CancellationToken ct,
    bool retain = false
  )
  {
    await EnsureConnectedAsync(ct);
    await _client.PublishStringAsync(topic, payload, retain: retain, cancellationToken: ct);
  }

  /// <summary>
  /// Publishes a binary payload to the given topic.
  /// </summary>
  /// <param name="topic">Topic on which to publish.</param>
  /// <param name="payload">Payload to publish.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <param name="retain">True to retain message, otherwise false (default: false).</param>
  public async Task PublishBinaryAsync(
    string topic,
    byte[] payload,
    CancellationToken ct,
    bool retain = false
  )
  {
    await EnsureConnectedAsync(ct);
    await _client.PublishBinaryAsync(topic, payload, retain: retain, cancellationToken: ct);
  }

  /// <summary>
  /// Publishes a JSON payload to the given topic.
  /// </summary>
  /// <param name="topic">Topic on which to publish.</param>
  /// <param name="payload">Payload to publish.</param>
  /// <param name="typeInfo">Type info for payload.</param>
  /// <param name="retain">True to retain message, otherwise fault (default: true).</param>
  /// <param name="stoppingToken">Cancellation token/</param>
  public Task PublishJsonAsync<T>(
    string topic,
    T payload,
    JsonTypeInfo<T> typeInfo,
    bool retain,
    CancellationToken stoppingToken
  ) => PublishAsync(topic, JsonSerializer.Serialize(payload, typeInfo), stoppingToken, retain);

  /// <summary>
  /// Disposes connection to MQTT server.
  /// </summary>
  public async ValueTask DisposeAsync()
  {
    await _shutdown.CancelAsync();
    _client.Dispose();
    _gate.Dispose();
    _shutdown.Dispose();
    LogDisconnected(_config.Host);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT connected to {Host}")]
  private partial void LogConnected(string host);

  [LoggerMessage(
    Level = LogLevel.Error,
    Message = "MQTT broker {Host} rejected the connection: {ResultCode}"
  )]
  partial void LogConnectRejected(string host, MqttClientConnectResultCode resultCode);

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT disconnected from {Host}")]
  private partial void LogDisconnected(string host);

  [LoggerMessage(
    Level = LogLevel.Warning,
    Message = "MQTT disconnected from {Host}: reason={Reason} reasonString={ReasonString}"
  )]
  partial void LogDisconnectReason(
    Exception? exception,
    string host,
    MqttClientDisconnectReason reason,
    string reasonString
  );

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT reconnected to {Host}")]
  private partial void LogReconnected(string host);

  [LoggerMessage(Level = LogLevel.Warning, Message = "MQTT reconnect failed; retrying in {Delay}s")]
  private partial void LogReconnectFailed(Exception ex, double delay);

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT subscribed to {Topic}")]
  private partial void LogSubscribed(string topic);
}
