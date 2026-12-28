using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Features;

namespace Batocera2Mqtt.Daemon.Startup;

/// <summary>
/// Handles sending discovery announcements on startup and after reconnecting.
/// </summary>
/// <param name="features">List of classes implementing <see cref="IFeature"/>.</param>
/// <param name="discovery">Discovery publisher.</param>
/// <param name="mqtt">MQTT connection, watched for reconnects.</param>
/// <param name="logger">Logger.</param>
public partial class DiscoveryAnnouncementWorker(
  IEnumerable<IFeature> features,
  DiscoveryPublisher discovery,
  MqttConnection mqtt,
  ILogger<DiscoveryAnnouncementWorker> logger
) : BackgroundService
{
  /// <summary>
  /// Entities published by earlier versions under a component or ID that has since
  /// changed. Their retained configs are cleared so Home Assistant drops them.
  /// </summary>
  private static readonly (string Component, string EntityId)[] RemovedEntities =
  [
    ("sensor", "screensaver"), // Now a binary_sensor.
    ("sensor", "selected_system"), // Now selected_platform.
    ("image", "selected_system_logo"), // Now selected_platform_logo.
    ("image", "screensaver_system_logo"), // Now screensaver_platform_logo.
  ];

  /// <inheritdoc />
  protected override Task ExecuteAsync(CancellationToken ct)
  {
    mqtt.OnReconnect(PublishAnnouncementsAsync);

    return StartupRetry.RunAsync(
      PublishAnnouncementsAsync,
      "Publishing discovery announcements",
      logger,
      ct
    );
  }

  /// <summary>
  /// Calls <c>AnnounceAsync()</c> on each class implementing <see cref="IFeature"/>.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private async Task PublishAnnouncementsAsync(CancellationToken ct)
  {
    foreach (var (component, entityId) in RemovedEntities)
      await discovery.RemoveAsync(component, entityId, ct);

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
