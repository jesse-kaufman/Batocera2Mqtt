using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features.Device;

namespace Batocera2Mqtt.Daemon;

public sealed class DiscoveryPublisher(
  MqttConnection mqtt,
  IConfiguration config,
  DeviceIdentity deviceIdentity
)
{
  private readonly string _deviceId = deviceIdentity.Id;
  private readonly string _prefix = config["DiscoveryPrefix"] ?? "homeassistant";

  /// <summary>
  /// Publishes a sensor discovery announcement for Home Assistant to ingest.
  /// </summary>
  /// <param name="sensorId">Unique ID for sensor topic.</param>
  /// <param name="sensor">Sensor discovery object.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task AnnounceSensorAsync(string sensorId, SensorDiscovery sensor, CancellationToken ct) =>
    mqtt.PublishJsonAsync(
      $"{_prefix}/sensor/{_deviceId}/{sensorId}/config",
      sensor with
      {
        StateTopic = $"{_deviceId}/state",
        Device = deviceIdentity.ToDeviceInfo(),
        UniqueId = $"{_deviceId}_{sensorId}",
      },
      AppJsonContext.Default.SensorDiscovery,
      retain: true,
      ct
    );
}
