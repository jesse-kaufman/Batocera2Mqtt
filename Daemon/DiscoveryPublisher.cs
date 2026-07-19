using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Daemon;

public sealed class DiscoveryPublisher(MqttConnection mqtt, IConfiguration config)
{
  private readonly string _prefix = config["DiscoveryPrefix"] ?? "homeassistant";
  private readonly string _deviceId = config["DeviceId"] ?? "batocera";
  private readonly string _deviceName = config["DeviceName"] ?? "Batocera";
  private const string StateTopic = "batocera/state";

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
        StateTopic = StateTopic,
        Device = new DeviceInfo(_deviceId, _deviceName),
        UniqueId = $"batocera_{sensorId}",
      },
      AppJsonContext.Default.SensorDiscovery,
      retain: true,
      ct
    );
}
