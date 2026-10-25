using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Features.SystemState.Models;

namespace Batocera2Mqtt.Features.SystemState;

/// <summary>
/// Handles publishing state payloads for Home Assistant entities.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity information for payload.</param>
public sealed class StatePublisher(MqttConnection mqtt, DeviceConfig deviceIdentity)
{
  /// <summary>
  /// Publishes state update for Home Assistant to ingest.
  /// </summary>
  /// <param name="payload">Object containing state and attributes.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishAsync(DeviceStatePayload payload, CancellationToken ct) =>
    mqtt.PublishJsonAsync(
      deviceIdentity.StateTopic,
      payload,
      AppJsonContext.Default.DeviceStatePayload,
      true,
      ct
    );
}
