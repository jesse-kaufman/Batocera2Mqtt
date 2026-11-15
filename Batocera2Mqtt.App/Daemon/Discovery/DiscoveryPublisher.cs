using System.Text.Json.Serialization.Metadata;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;

namespace Batocera2Mqtt.Daemon.Discovery;

/// <summary>
/// Handles publishing discovery payloads for Home Assistant entities.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity information for payload.</param>
/// <param name="options">Discovery options read from app settings.</param>
public sealed class DiscoveryPublisher(
  MqttConnection mqtt,
  DeviceConfig deviceIdentity,
  DiscoveryOptions options
)
{
  /// <summary>
  /// Discovery topic prefix (default: "homeassitant").
  /// </summary>
  private readonly string _prefix = options.Prefix;

  /// <summary>
  /// Publishes an entity discovery announcement for Home Assistant to ingest.
  /// - Sets discovery topic
  /// </summary>
  /// <param name="entityId">Unique ID of entity.</param>
  /// <param name="discovery">Discovery payload (SensorDiscovery, ButtonDiscovery, etc.).</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  public Task AnnounceAsync<T>(string entityId, T discovery, CancellationToken stoppingToken)
    where T : DiscoveryBase, IDiscovery
  {
    var topic = $"{_prefix}/{T.Component}/{deviceIdentity.DeviceId}/{entityId}/config";

    var payload = (T)discovery.WithIdentity(deviceIdentity, entityId, T.Component);

    var typeInfo = (JsonTypeInfo<T>)AppJsonContext.Default.GetTypeInfo(typeof(T))!;
    return mqtt.PublishJsonAsync(topic, payload, typeInfo, true, stoppingToken);
  }

  /// <summary>
  /// Removes an entity from Home Assistant by clearing its retained discovery config.
  /// </summary>
  /// <param name="component">Component type (e.g. <c>sensor</c>).</param>
  /// <param name="entityId">ID of entity to remove.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  public Task RemoveAsync(string component, string entityId, CancellationToken stoppingToken) =>
    mqtt.PublishAsync(
      $"{_prefix}/{component}/{deviceIdentity.DeviceId}/{entityId}/config",
      "",
      stoppingToken,
      retain: true
    );
}
