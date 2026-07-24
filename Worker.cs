using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features;

namespace Batocera2Mqtt;

public sealed class MqttWorker(
  MqttConnection mqtt,
  IEnumerable<ISensorFeature> features,
  DiscoveryPublisher discovery,
  ILogger<MqttWorker> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken ct)
  {
    await mqtt.ConnectAsync(ct);
    foreach (var f in features)
      await f.AnnounceAsync(discovery, ct);
    logger.LogInformation("Announced {Count} features", features.Count());
    await Task.Delay(Timeout.Infinite, ct);
  }
}
