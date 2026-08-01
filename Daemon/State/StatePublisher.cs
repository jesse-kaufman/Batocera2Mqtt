using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Mqtt;

namespace Batocera2Mqtt.Daemon.State;

/// <summary>
/// Handles publishing state payloads for Home Assistant entities.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity information for payload.</param>
public sealed class StatePublisher(MqttConnection mqtt, DeviceIdentity deviceIdentity)
{
  /// <summary>
  /// Publishes state update for Home Assistant to ingest.
  /// </summary>
  /// <param name="device">Device object containing state and attributes.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishAsync(Device device, CancellationToken ct) =>
    mqtt.PublishJsonAsync(
      deviceIdentity.StateTopic,
      new DeviceStatePayload(device.State, device.Attributes),
      AppJsonContext.Default.DeviceStatePayload,
      true,
      ct
    );
}
