using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Features.GameControllers;

public sealed partial class GameControllersFeature
{
  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    //
    // Controller count (sensor)
    //
    Entity.Create(
      "controller_count",
      new DiscoverySensor
      {
        Name = "Controller Count",
        StateTopic = deviceIdentity.StateTopic,
        UnitOfMeasurement = "controller(s)",
        Icon = "mdi:controller",
        ValueTemplate = "{{ value_json.attributes.controller_count | int(0) }}",
      }
    ),
    //
    // Connected controller list (sensor)
    //
    Entity.Create(
      "connected_controllers",
      new DiscoverySensor
      {
        Name = "Connected Controllers",
        StateTopic = deviceIdentity.StateTopic,
        Icon = "mdi:controller",
        ValueTemplate = "{{ value_json.attributes.connected_controllers.values() | join(', ') }}",
      }
    ),
  ];
}
