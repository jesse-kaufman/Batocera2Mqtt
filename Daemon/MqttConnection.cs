using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MQTTnet;

namespace Batocera2Mqtt.Daemon;

public sealed class MqttConnection(IConfiguration config, ILogger<MqttConnection> logger)
  : IAsyncDisposable
{
  private readonly IMqttClient _client = new MqttClientFactory().CreateMqttClient();

  public async Task ConnectAsync(CancellationToken ct)
  {
    var options = new MqttClientOptionsBuilder()
      .WithTcpServer(config["Mqtt:Host"], int.Parse(config["Mqtt:Port"] ?? "1883"))
      .WithCredentials(config["Mqtt:Username"], config["Mqtt:Password"])
      .WithClientId(config["Mqtt:ClientId"] ?? "batocera2mqtt")
      .Build();
    await _client.ConnectAsync(options, ct);
    logger.LogInformation("MQTT connected to {Host}", config["Mqtt:Host"]);
  }

  public Task PublishAsync(
    string topic,
    string payload,
    CancellationToken ct,
    bool retain = false
  ) => _client.PublishStringAsync(topic, payload, retain: retain, cancellationToken: ct);

  public Task PublishJsonAsync<T>(
    string topic,
    T payload,
    JsonTypeInfo<T> typeInfo,
    bool retain,
    CancellationToken ct
  ) => PublishAsync(topic, JsonSerializer.Serialize(payload, typeInfo), ct, retain);

  public ValueTask DisposeAsync()
  {
    _client.Dispose();
    return ValueTask.CompletedTask;
  }
}
