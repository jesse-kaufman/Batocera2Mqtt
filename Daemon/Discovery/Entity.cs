using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Daemon.Discovery;

public static class Entity
{
  public static IEntityDefinition Create<T>(string id, T discovery)
    where T : DiscoveryBase, IDiscovery => new EntityDefinition<T>(id, discovery);
}
