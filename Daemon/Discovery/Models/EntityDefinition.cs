namespace Batocera2Mqtt.Daemon.Discovery.Models;

public sealed record EntityDefinition<T>(string Id, T Discovery) : IEntityDefinition
  where T : DiscoveryBase, IDiscovery
{
  public Task AnnounceAsync(DiscoveryPublisher discovery, CancellationToken ct) =>
    discovery.AnnounceAsync(Id, Discovery, ct);
}
