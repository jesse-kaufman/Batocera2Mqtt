using System.Diagnostics;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Mqtt;

namespace Batocera2Mqtt.Daemon.State;

/// <summary>
/// Publishes game cover art and system logos to Home Assistant.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity for the image topics.</param>
/// <param name="options">App options holding image paths.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class ImagePublisher(
  MqttConnection mqtt,
  DeviceIdentity deviceIdentity,
  AppOptions options,
  ILogger<ImagePublisher> logger
)
{
  /// <summary>
  /// Width and height of converted system logos, in pixels.
  /// </summary>
  private const int LogoSize = 512;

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
  /// Looks for cover art next to the ROM, following Batocera's convention of
  /// <c>&lt;rom-dir&gt;/images/&lt;rom-name&gt;-thumb.&lt;ext&gt;</c>.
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

    LogCoverFound(romPath);

    // Batocera strips everything from the first dot, so "Game v1.2.zip" looks
    // for "Game v1-thumb.*".
    var romName = Path.GetFileName(romPath);
    var dot = romName.IndexOf('.', StringComparison.Ordinal);
    var baseName = dot < 0 ? romName : romName[..dot];

    return Directory
      .EnumerateFiles(imageDir, $"{baseName}-thumb.*", SearchOption.TopDirectoryOnly)
      .FirstOrDefault();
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

    return await ConvertSvgAsync(svg, cached, ct);
  }

  /// <summary>
  /// Converts an SVG logo to PNG using rsvg-convert, which ships with Batocera.
  /// </summary>
  /// <param name="svgPath">Source SVG.</param>
  /// <param name="pngPath">Destination PNG in the cache directory.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to the converted PNG, or null when conversion failed.</returns>
  /// <exception cref="InvalidOperationException"></exception>
  private async Task<string?> ConvertSvgAsync(string svgPath, string pngPath, CancellationToken ct)
  {
    LogConvertingSvg(svgPath);

    // Theme logos are wide, so rendering straight to a square canvas pins the
    // artwork to a corner. Wrapping it centres the image first; if the source
    // has no readable dimensions, fall back to converting it as-is.
    string? wrapped = null;

    try
    {
      Directory.CreateDirectory(Path.GetDirectoryName(pngPath)!);

      var square = SvgSquare.Wrap(svgPath, LogoSize);
      if (square is not null)
      {
        wrapped = Path.Combine(Path.GetTempPath(), $"b2m-{Guid.NewGuid():N}.svg");
        await File.WriteAllTextAsync(wrapped, square, ct);
      }

      // A wrapped SVG is already square with the artwork centred, so it is
      // rendered at its natural size. Only an unwrapped source needs rsvg to do
      // the fitting, and that leaves the artwork against one edge.
      List<string> args = ["--format=png", "--background-color=none"];

      if (wrapped is null)
        args.AddRange([$"--width={LogoSize}", $"--height={LogoSize}", "--keep-aspect-ratio"]);

      args.AddRange(["--output", pngPath, wrapped ?? svgPath]);

      using var process =
        Process.Start(new ProcessStartInfo("rsvg-convert", args) { RedirectStandardError = true })
        ?? throw new InvalidOperationException("Could not start rsvg-convert");

      var stderr = await process.StandardError.ReadToEndAsync(ct);
      await process.WaitForExitAsync(ct);

      if (process.ExitCode == 0 && File.Exists(pngPath))
      {
        LogConverted(svgPath);
        return pngPath;
      }

      LogConversionFailed(null, svgPath, stderr.Trim());
      return null;
    }
    catch (OperationCanceledException)
    {
      throw;
    }
    catch (Exception ex)
    {
      LogConversionFailed(ex, svgPath, ex.Message);
      return null;
    }
    finally
    {
      if (wrapped is not null)
      {
        try
        {
          File.Delete(wrapped);
        }
        catch (IOException)
        {
          // Leaving a temp file behind is not worth masking the real result.
        }
      }
    }
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "ROM path issue: {Issue} - {Path}")]
  private partial void LogRomPathIssue(string issue, string path);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Cover image found: {CoverPath}")]
  private partial void LogCoverNotFound(string coverPath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Cover image found: {CoverPath}")]
  private partial void LogCoverFound(string coverPath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Serving cached file: {FilePath}")]
  private partial void LogCacheHit(string filePath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Finding cover for system ID: {SystemId}")]
  private partial void LogFindingSystemLogo(string? systemId);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Image path: {Path}")]
  private partial void LogConvertingSvg(string path);

  [LoggerMessage(Level = LogLevel.Information, Message = "Published image {Path} ({Bytes} bytes)")]
  private partial void LogPublished(string path, int bytes);

  [LoggerMessage(Level = LogLevel.Information, Message = "Converted {Path} to PNG")]
  private partial void LogConverted(string path);

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not convert {Path}: {Error}")]
  private partial void LogConversionFailed(Exception? exception, string path, string error);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not publish image {Path}")]
  private partial void LogPublishFailed(Exception exception, string path);
}
