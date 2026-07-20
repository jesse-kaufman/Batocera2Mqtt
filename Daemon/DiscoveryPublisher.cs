using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features.Device;

namespace Batocera2Mqtt.Daemon;

public sealed class DiscoveryPublisher(
  MqttConnection mqtt,
  DeviceIdentity deviceIdentity,
  DiscoveryOptions options
)
{
  private readonly string _prefix = options.Prefix;

  /// <summary>
  /// Publishes a sensor discovery announcement for Home Assistant to ingest.
  /// </summary>
  /// <param name="sensorId">Unique ID for sensor topic.</param>
  /// <param name="sensor">Sensor discovery object.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task AnnounceSensorAsync(string sensorId, SensorDiscovery sensor, CancellationToken ct) =>
    mqtt.PublishJsonAsync(
      $"{_prefix}/sensor/{deviceIdentity.Id}/{sensorId}/config",
      sensor with
      {
        StateTopic = deviceIdentity.StateTopic,
        Device = deviceIdentity.ToDeviceInfo(),
        UniqueId = $"{deviceIdentity.Id}_{sensorId}",
      },
      AppJsonContext.Default.SensorDiscovery,
      retain: true,
      ct
    );
}
