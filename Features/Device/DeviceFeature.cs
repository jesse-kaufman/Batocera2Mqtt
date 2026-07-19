using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Features.Device;

public sealed class DeviceFeature(DiscoveryPublisher discovery) : ISensorFeature
{
  public IReadOnlySet<BatoceraEvent> Handles { get; } = new HashSet<BatoceraEvent>();

  public Task AnnounceAsync(CancellationToken ct) =>
    discovery.AnnounceSensorAsync(
      "state",
      new SensorDiscovery(
        Name: "Batocera",
        StateTopic: "batocera/state",
        ValueTemplate: "{{ value_json.state }}",
        JsonAttributesTopic: "batocera/state",
        JsonAttributesTemplate: "{{ value_json.attributes | tojson }}"
      ),
      ct
    );

  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    Task.CompletedTask;
}
