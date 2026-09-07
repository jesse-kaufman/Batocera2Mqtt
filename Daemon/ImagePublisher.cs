using System.Xml.Linq;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Mqtt;

namespace Batocera2Mqtt.Daemon;

/// <summary>
/// Publishes game cover art and system logos to Home Assistant.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity for the image topics.</param>
/// <param name="options">App options holding image paths.</param>
/// <param name="svgConverter">SVG converter class instance.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class ImagePublisher(
  MqttConnection mqtt,
  DeviceConfig deviceIdentity,
  AppOptions options,
  SvgConverter svgConverter,
  ILogger<ImagePublisher> logger
)
{
  /// <summary>
  /// Publishes cover art for the given ROM, falling back to the default image
  /// when none is found or no game is running.
  /// </summary>
  /// <param name="romPath">Path to the running ROM, or null when idle.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishGameCoverAsync(string? romPath, CancellationToken ct) =>
    PublishAsync(deviceIdentity.CurrentGameImageTopic, FindCover(romPath), ct);

  /// <summary>
  /// Publishes the logo for the given system, falling back to the default image
  /// when the theme has no matching logo.
  /// </summary>
  /// <param name="systemId">Batocera system id, or null when unknown.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task PublishSystemLogoAsync(string? systemId, CancellationToken ct) =>
    await PublishAsync(
      deviceIdentity.SelectedSystemLogoTopic,
      await FindSystemLogoAsync(systemId, ct),
      ct
    );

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
  /// <param name="ct">Cancellation token.</param>
  private async Task PublishAsync(string topic, string? path, CancellationToken ct)
  {
    var imagePath = path ?? options.DefaultImage;

    try
    {
      var bytes = await File.ReadAllBytesAsync(imagePath, ct);
      await mqtt.PublishBinaryAsync(topic, bytes, ct, retain: true);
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
  /// Looks for cover art for the given ROM.
  /// </summary>
  /// <param name="romPath">Path to the ROM, or null when idle.</param>
  /// <returns>Path to the cover image, or null when there is none.</returns>
  private string? FindCover(string? romPath)
  {
    if (string.IsNullOrWhiteSpace(romPath))
    {
      LogRomPathIssue("ROM path not set", romPath ?? "");
      return null;
    }

    var fromGameXml = FindCoverFromGameXml();
    if (fromGameXml is not null)
    {
      LogCoverFound(fromGameXml);
      return fromGameXml;
    }

    return FindCoverByConvention(romPath);
  }

  /// <summary>
  /// Reads the thumbnail path for <paramref name="romPath"/> from temporary `game.xml` file.
  /// </summary>
  /// <returns>Path to the cover image, or null when unavailable.</returns>
  private string? FindCoverFromGameXml()
  {
    if (!File.Exists(options.GameXmlPath))
      return null;

    try
    {
      var doc = XDocument.Load(options.GameXmlPath);
      var thumbnail = doc.Descendants("game").FirstOrDefault()?.Element("thumbnail")?.Value;

      return !string.IsNullOrWhiteSpace(thumbnail) && File.Exists(thumbnail) ? thumbnail : null;
    }
    catch (Exception ex) when (ex is IOException or System.Xml.XmlException)
    {
      LogGameXmlReadFailed(ex, options.GameXmlPath);
      return null;
    }
  }

  /// <summary>
  /// Looks for cover art next to the ROM, following Batocera's convention of
  /// <c>{rom-dir}/images/{rom-name}-thumb.{ext}</c>.
  /// </summary>
  /// <param name="romPath">Path to the running ROM.</param>
  /// <returns>Path to the cover image, or null when there is none.</returns>
  private string? FindCoverByConvention(string romPath)
  {
    var romDir = Path.GetDirectoryName(romPath);
    if (string.IsNullOrEmpty(romDir))
    {
      LogRomPathIssue("ROM dir empty", romDir ?? "");
      return null;
    }

    var imageDir = Path.Combine(romDir, "images");
    if (!Directory.Exists(imageDir))
    {
      LogRomPathIssue("Images dir not found", imageDir);
      return null;
    }

    // Only the final extension is dropped: game names often contain dots, as in
    // "Super Smash Bros. Wii U.wud", whose image is "Super Smash Bros. Wii U-thumb.png".
    var baseName = Path.GetFileNameWithoutExtension(romPath);

    var coverDir = Directory
      .EnumerateFiles(imageDir, $"{baseName}-thumb.*", SearchOption.TopDirectoryOnly)
      .FirstOrDefault();

    if (coverDir is null)
    {
      LogRomPathIssue("No matching images in images dir", imageDir, baseName);
      return null;
    }

    LogCoverFound(coverDir);
    return coverDir;
  }

  /// <summary>
  /// Looks for a system logo in the configured theme's logo directory. Themes
  /// ship mostly SVG, which Home Assistant renders less reliably than PNG, so an
  /// SVG is converted once and cached.
  /// </summary>
  /// <param name="systemId">Batocera system id, or null when unknown.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to a PNG logo, or null when the theme has none.</returns>
  private async Task<string?> FindSystemLogoAsync(string? systemId, CancellationToken ct)
  {
    LogFindingSystemLogo(systemId);
    if (string.IsNullOrWhiteSpace(systemId) || !Directory.Exists(options.SystemLogoDirectory))
      return null;

    // Guard against a system id that could escape the logo directory.
    if (
      systemId.Contains('/', StringComparison.Ordinal)
      || systemId.Contains("..", StringComparison.Ordinal)
    )
      return null;

    var png = Path.Combine(options.SystemLogoDirectory, $"{systemId}.png");
    if (File.Exists(png))
      return png;

    var svg = Path.Combine(options.SystemLogoDirectory, $"{systemId}.svg");
    if (!File.Exists(svg))
      return null;

    var cached = Path.Combine(options.LogoCacheDirectory, $"{systemId}.png");
    if (File.Exists(cached) && File.GetLastWriteTimeUtc(cached) >= File.GetLastWriteTimeUtc(svg))
    {
      LogCacheHit(cached);
      return cached;
    }

    return await svgConverter.ConvertSvgAsync(svg, cached, ct);
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "ROM path issue: {Issue} - {Path}/{Filename}")]
  private partial void LogRomPathIssue(string issue, string path, string filename = "");

  [LoggerMessage(Level = LogLevel.Debug, Message = "Cover image found: {CoverPath}")]
  private partial void LogCoverFound(string coverPath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Could not read game list snapshot {Path}")]
  private partial void LogGameXmlReadFailed(Exception exception, string path);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Serving cached file: {FilePath}")]
  private partial void LogCacheHit(string filePath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Finding cover for system ID: {SystemId}")]
  private partial void LogFindingSystemLogo(string? systemId);

  [LoggerMessage(Level = LogLevel.Information, Message = "Published image {Path} ({Bytes} bytes)")]
  private partial void LogPublished(string path, int bytes);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not publish image {Path}")]
  private partial void LogPublishFailed(Exception exception, string path);
}
