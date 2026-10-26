using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Features;

namespace Batocera2Mqtt.Daemon.Startup;

public partial class AnnouncementWorker(
  IEnumerable<IFeature> features,
  DiscoveryPublisher discovery,
  ILogger<AnnouncementWorker> logger
) : BackgroundService
{
  protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
    StartupRetry.RunAsync(
      async token =>
      {
        var count = 0;
        foreach (var f in features)
        {
          await f.AnnounceAsync(discovery, token);
          count++;
        }

        LogFeatures(count);
      },
      "Publishing discovery announcements",
      logger,
      stoppingToken
    );

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Sending discovery announcements for {Count} entities"
  )]
  private partial void LogFeatures(int count);
}
