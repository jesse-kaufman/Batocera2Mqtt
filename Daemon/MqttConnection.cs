using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Batocera2Mqtt.Daemon.Options;
using MQTTnet;

namespace Batocera2Mqtt.Daemon;

public sealed partial class MqttConnection(ILogger<MqttConnection> logger, MqttOptions config)
  : IAsyncDisposable
{
  /// <summary>
  /// MQTT client.
  /// </summary>
  private readonly IMqttClient _client = new MqttClientFactory().CreateMqttClient();

  /// <summary>
  /// Opens connection to MQTT server.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public async Task ConnectAsync(CancellationToken ct)
  {
    var options = new MqttClientOptionsBuilder()
      .WithTcpServer(config.Host, config.Port)
      .WithCredentials(config.Username, config.Password)
      .WithClientId(config.ClientId)
      .Build();
    await _client.ConnectAsync(options, ct);
    LogConnected(config.Host);
  }

  /// <summary>
  /// Publishes a string payload to the given topic.
  /// </summary>
  /// <param name="topic">Topic on which to publish.</param>
  /// <param name="payload">Payload to publish.</param>
  /// <param name="ct">Cancellation token/</param>
  /// <param name="retain">True to retain message, otherwise fault (default: true).</param>
  public Task PublishAsync(
    string topic,
    string payload,
    CancellationToken ct,
    bool retain = false
  ) => _client.PublishStringAsync(topic, payload, retain: retain, cancellationToken: ct);

  /// <summary>
  /// Publishes a JSON payload to the given topic.
  /// </summary>
  /// <param name="topic">Topic on which to publish.</param>
  /// <param name="payload">Payload to publish.</param>
  /// <param name="typeInfo">Type info for payload.</param>
  /// <param name="retain">True to retain message, otherwise fault (default: true).</param>
  /// <param name="ct">Cancellation token/</param>
  public Task PublishJsonAsync<T>(
    string topic,
    T payload,
    JsonTypeInfo<T> typeInfo,
    bool retain,
    CancellationToken ct
  ) => PublishAsync(topic, JsonSerializer.Serialize(payload, typeInfo), ct, retain);

  /// <summary>
  /// Disposes connection to MQTT server.
  /// </summary>
  public ValueTask DisposeAsync()
  {
    _client.Dispose();
    LogDisconnected(config.Host);
    return ValueTask.CompletedTask;
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT connected to {Host}")]
  private partial void LogConnected(string host);

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT disconnected from {Host}")]
  private partial void LogDisconnected(string host);
}
