namespace Batocera2Mqtt.Daemon.Discovery;

public interface IEntityDefinition
{
  public string Id { get; }
  public Task AnnounceAsync(DiscoveryPublisher discovery, CancellationToken stoppingToken);
}
