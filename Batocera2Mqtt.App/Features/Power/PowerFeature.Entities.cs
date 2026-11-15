using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Features.Power;

public sealed partial class PowerFeature
{
  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    //
    // Shutdown button
    //
    Entity.Create(
      "shutdown",
      new DiscoveryButton
      {
        Name = "Shutdown",
        EntityCategory = "config",
        Icon = "mdi:power",
        CommandTopic = deviceIdentity.CommandTopic,
        PayloadPress = "shutdown",
      }
    ),
    //
    // Reboot button
    //
    Entity.Create(
      "reboot",
      new DiscoveryButton
      {
        Name = "Reboot",
        EntityCategory = "config",
        Icon = "mdi:restart",
        CommandTopic = deviceIdentity.CommandTopic,
        PayloadPress = "reboot",
      }
    ),
  ];
}
