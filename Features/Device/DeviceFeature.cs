using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Features.Device;

public sealed class DeviceFeature(DiscoveryPublisher discovery, DeviceIdentity deviceIdentity)
  : ISensorFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } = new HashSet<BatoceraEvent>();

  /// <inheritdoc />
  public Task AnnounceAsync(CancellationToken ct) =>
    discovery.AnnounceSensorAsync(
      "state",
      new SensorDiscovery()
      {
        Name = deviceIdentity.Name,
        ValueTemplate = "{{ value_json.state }}",
        JsonAttributesTopic = deviceIdentity.StateTopic,
        JsonAttributesTemplate = "{{ value_json.attributes | tojson }}",
      },
      ct
    );

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    Task.CompletedTask;
}
