using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Daemon;

public sealed class DiscoveryPublisher(MqttConnection mqtt, IConfiguration config)
{
  private readonly string _prefix = config["DiscoveryPrefix"] ?? "homeassistant";

  public Task AnnounceSensorAsync(string objectId, SensorDiscovery sensor, CancellationToken ct) =>
    mqtt.PublishJsonAsync(
      $"{_prefix}/sensor/batocera/{objectId}/config",
      sensor with
      {
        Device = DeviceInfo.Default,
        UniqueId = $"batocera_{objectId}",
      },
      AppJsonContext.Default.SensorDiscovery,
      retain: true,
      ct
    );
}
