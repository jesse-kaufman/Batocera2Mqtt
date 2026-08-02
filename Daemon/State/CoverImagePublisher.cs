using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Mqtt;

namespace Batocera2Mqtt.Daemon.State;

/// <summary>
/// Publishes cover art for the running game to Home Assistant.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity for the image topic.</param>
/// <param name="options">App options holding the default image path.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class CoverImagePublisher(
  MqttConnection mqtt,
  DeviceIdentity deviceIdentity,
  AppOptions options,
  ILogger<CoverImagePublisher> logger
)
{
  /// <summary>
  /// Publishes the cover for the given ROM, falling back to the default image
  /// when none is found or no game is running.
  /// </summary>
  /// <param name="romPath">Path to the running ROM, or null when idle.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task PublishAsync(string? romPath, CancellationToken ct)
  {
    var imagePath = FindCover(romPath) ?? options.DefaultImage;

    try
    {
      var bytes = await File.ReadAllBytesAsync(imagePath, ct);
      await mqtt.PublishBinaryAsync(deviceIdentity.CurrentGameImageTopic, bytes, ct, retain: true);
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

  /// <summary>
  /// Looks for cover art next to the ROM, following Batocera's convention of
  /// <c>&lt;rom-dir&gt;/images/&lt;rom-name&gt;-thumb.&lt;ext&gt;</c>.
  /// </summary>
  /// <param name="romPath">Path to the ROM, or null when idle.</param>
  /// <returns>Path to the cover image, or null when there is none.</returns>
  private static string? FindCover(string? romPath)
  {
    if (string.IsNullOrWhiteSpace(romPath))
      return null;

    var romDir = Path.GetDirectoryName(romPath);
    if (string.IsNullOrEmpty(romDir))
      return null;

    var imageDir = Path.Combine(romDir, "images");
    if (!Directory.Exists(imageDir))
      return null;

    // Batocera strips everything from the first dot, so "Game v1.2.zip" looks
    // for "Game v1-thumb.*".
    var romName = Path.GetFileName(romPath);
    var dot = romName.IndexOf('.', StringComparison.Ordinal);
    var baseName = dot < 0 ? romName : romName[..dot];

    return Directory
      .EnumerateFiles(imageDir, $"{baseName}-thumb.*", SearchOption.TopDirectoryOnly)
      .FirstOrDefault();
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Published cover {Path} ({Bytes} bytes)")]
  private partial void LogPublished(string path, int bytes);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not publish cover {Path}")]
  private partial void LogPublishFailed(Exception exception, string path);
}
