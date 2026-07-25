using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Features.Device;

public sealed class DeviceFeature(DeviceIdentity deviceIdentity) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } = new HashSet<BatoceraEvent>();

  /// <inheritdoc />
  public IReadOnlyList<SensorDefinition> Sensors { get; } =
  [
    new SensorDefinition(
      "state",
      new SensorDiscovery()
      {
        Name = deviceIdentity.Name,
        ValueTemplate = "{{ value_json.state }}",
        JsonAttributesTopic = deviceIdentity.StateTopic,
        JsonAttributesTemplate = "{{ value_json.attributes | tojson }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    Task.CompletedTask;
}
