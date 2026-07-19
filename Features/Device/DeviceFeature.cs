using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Common.Json;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Features.Device;

public sealed class DeviceFeature(MqttConnection mqtt) : ISensorFeature
{
  public IReadOnlySet<BatoceraEvent> Handles { get; } = new HashSet<BatoceraEvent>();

  public Task AnnounceAsync(CancellationToken ct) =>
    mqtt.PublishJsonAsync(
      "test/sensor/batocera/state/config",
      new SensorDiscovery(
        Name: "Batocera",
        UniqueId: "batocera_state",
        StateTopic: "batocera/state",
        Device: DeviceInfo.Default,
        ValueTemplate: "{{ value_json.state }}",
        JsonAttributesTopic: "batocera/state",
        JsonAttributesTemplate: "{{ value_json.attributes | tojson }}"
      ),
      AppJsonContext.Default.SensorDiscovery,
      retain: true,
      ct
    );

  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    Task.CompletedTask;
}
