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
  }

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Sending discovery announcements for {Count} entities"
  )]
  private partial void LogFeatures(int count);
}
