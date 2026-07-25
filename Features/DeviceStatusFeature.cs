using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Features;

public sealed class DeviceStatusFeature(DeviceIdentity deviceIdentity) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } = new HashSet<BatoceraEvent>();

  /// <inheritdoc />
  public IReadOnlyList<ButtonDefinition> Buttons { get; } = [];

  /// <inheritdoc />
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "state",
      new DiscoverySensor()
      {
        Name = deviceIdentity.Name,
        StateTopic = deviceIdentity.StateTopic,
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
