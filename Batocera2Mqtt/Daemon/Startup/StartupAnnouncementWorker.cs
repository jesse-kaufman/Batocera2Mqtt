using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Features;

namespace Batocera2Mqtt.Daemon.Startup;

/// <summary>
/// Handles sending discovery announcements on startup.
/// </summary>
/// <param name="features">List of classes implementing <see cref="IFeature"/>.</param>
/// <param name="discovery">Discovery publisher.</param>
/// <param name="logger">Logger./param>
public partial class DiscoveryAnnouncementWorker(
  IEnumerable<IFeature> features,
  DiscoveryPublisher discovery,
  ILogger<DiscoveryAnnouncementWorker> logger
) : BackgroundService
{
  /// <inheritdoc />
  protected override Task ExecuteAsync(CancellationToken ct) =>
    StartupRetry.RunAsync(
      PublishAnnouncementsAsync,
      "Publishing discovery announcements",
      logger,
      ct
    );

  /// <summary>
  /// Calls <c>AnnounceAsync()</c> on each class implementing <see cref="IFeature"/>.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private async Task PublishAnnouncementsAsync(CancellationToken ct)
  {
    var count = 0;
    foreach (var f in features)
    {
      await f.AnnounceAsync(discovery, ct);
      count++;
    }

    LogFeatures(count);
  }

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Sending discovery announcements for {Count} entities"
  )]
  private partial void LogFeatures(int count);
}
