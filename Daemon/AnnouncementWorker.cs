using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Features;

namespace Batocera2Mqtt.Daemon;

public partial class AnnouncementWorker(
  IEnumerable<IFeature> features,
  DiscoveryPublisher discovery,
  ILogger<AnnouncementWorker> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken ct)
  {
    foreach (var f in features)
      await f.AnnounceAsync(discovery, ct);
    var count = features.Count();
    LogFeatures(count);
    await Task.Delay(Timeout.Infinite, ct);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT connected to {Count}")]
  private partial void LogFeatures(int count);
}
