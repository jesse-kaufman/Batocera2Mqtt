using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.SystemState;

/// <summary>
/// Handles main device sensor state/attributes.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
public sealed class SystemStateFeature(DeviceConfig deviceIdentity) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } = new HashSet<BatoceraEvent>();

  /// <inheritdoc />
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    //
    // Batocera device state (sensor)
    //
    Entity.Create(
      "state",
      new DiscoverySensor()
      {
        // Main entity: HA names it after the device.
        Name = null,
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.state }}",
        JsonAttributesTopic = deviceIdentity.StateTopic,
        JsonAttributesTemplate = "{{ value_json.attributes | tojson }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) => Task.CompletedTask;
}
