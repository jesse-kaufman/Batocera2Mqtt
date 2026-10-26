using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Features.SystemState;

/// <summary>
/// Publishes game cover art and system logos to Home Assistant.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity for the image topics.</param>
/// <param name="options">App options holding image paths.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class ImagePublisher(
  MqttConnection mqtt,
  DeviceConfig deviceIdentity,
  AppOptions options,
  ILogger<ImagePublisher> logger
)
{
  /// <summary>
  /// Publishes cover art for the given ROM, falling back to the default image
  /// when none is found or no game is running.
  /// </summary>
  /// <param name="gameCoverPath">Path to the running game's cover or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishGameCoverAsync(string? gameCoverPath, CancellationToken ct) =>
    PublishAsync(deviceIdentity.CurrentGameImageTopic, gameCoverPath, ct);

  /// <summary>
  /// Publishes the logo for the given system, falling back to the default image
  /// when the theme has no matching logo.
  /// </summary>
  /// <param name="systemLogoPath">Gaming system logo path or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task PublishSystemLogoAsync(string? systemLogoPath, CancellationToken ct) =>
    await PublishAsync(deviceIdentity.SelectedSystemLogoTopic, systemLogoPath, ct);

  /// <summary>
  /// Resets both images to the default, for when the device powers down or sleeps.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public async Task ResetAsync(CancellationToken ct)
  {
    await PublishAsync(deviceIdentity.CurrentGameImageTopic, null, ct);
    await PublishAsync(deviceIdentity.SelectedSystemLogoTopic, null, ct);
  }

  /// <summary>
  /// Publishes an image to a topic, falling back to the configured default when
  /// no file was found.
  /// </summary>
  /// <param name="topic">Topic to publish on.</param>
  /// <param name="path">Resolved image path, or null to use the default.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  private async Task PublishAsync(string topic, string? path, CancellationToken stoppingToken)
  {
    var imagePath = path ?? options.DefaultImage;

    try
    {
      var bytes = await File.ReadAllBytesAsync(imagePath, stoppingToken);
      await mqtt.PublishBinaryAsync(topic, bytes, stoppingToken, retain: true);
      LogPublished(imagePath, bytes.Length);
    }
    catch (OperationCanceledException)
    {
      throw;
    }
    catch (Exception ex)
    {
      LogPublishFailed(ex, imagePath);
    }
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Published image {Path} ({Bytes} bytes)")]
  private partial void LogPublished(string path, int bytes);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not publish image {Path}")]
  private partial void LogPublishFailed(Exception exception, string path);
}
