using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features.CurrentGame;

namespace Batocera2Mqtt.Features;

public partial class ImageHelpers(
  AppOptions options,
  GameInfo gameInfo,
  SvgConverter svgConverter,
  ILogger<ImageHelpers> logger
)
{
  /// <summary>
  /// Looks for cover art for the given ROM, preferring the game list snapshot's
  /// thumbnail path and falling back to Batocera's naming convention when that
  /// snapshot is missing, stale, or has no thumbnail.
  /// </summary>
  /// <param name="romPath">Path to the ROM, or null when idle.</param>
  /// <returns>Path to the cover image, or null when there is none.</returns>
  public string? FindCover(string? romPath)
  {
    if (string.IsNullOrWhiteSpace(romPath))
    {
      LogRomPathIssue("ROM path not set", romPath ?? "");
      return null;
    }

    var thumbnailPath = gameInfo.Read(romPath)?.ThumbnailPath;
    if (thumbnailPath is not null)
    {
      LogCoverFound(thumbnailPath);
      return thumbnailPath;
    }

    return FindCoverByConvention(romPath);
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
  public async Task<string?> FindSystemLogoAsync(string? systemId, CancellationToken ct)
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

    var sourceLogo = GetSystemLogoPath(systemId);
    if (sourceLogo is null)
      return null;

    // Return path to PNGs as they are.
    if (sourceLogo.EndsWith("png"))
      return sourceLogo;

    // Convert and cache SVGs
    return await ConvertSvgSystemLogoAsync(systemId, sourceLogo, ct);
  }

  /// <summary>
  /// Gets path to system logo, whether PNG or SVG.
  /// </summary>
  /// <param name="systemId">Game system ID.</param>
  /// <returns>Path to logo or null if none found.</returns>
  private string? GetSystemLogoPath(string? systemId)
  {
    // Prefer SVG logo over PNG
    foreach (var ext in (string[])["svg", "png"])
    {
      // Prefer white text logo
      var logo = Path.Combine(options.SystemLogoDirectory, $"{systemId}-w.{ext}");
      if (File.Exists(logo))
        return logo;

      // Fall back to base logo
      logo = Path.Combine(options.SystemLogoDirectory, $"{systemId}.{ext}");
      if (File.Exists(logo))
        return logo;
    }

    return null;
  }

  /// <summary>
  /// Tries to get system logo from SVG source with cache.
  /// <para>
  /// Returns path to cached PNG if found. If no cache,
  /// checks for <c>{systemId}-w.svg</c> or <c>{systemId}.svg</c> in logos directory and converts
  /// to PNG if found. If not found or conversion fails, null is returned.
  /// </para>
  /// </summary>
  /// <param name="systemId">ID of gaming system.</param>
  /// <param name="svgPath">Path to source SVG.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to cached PNG; null if not found or conversion failed.</returns>
  private async Task<string?> ConvertSvgSystemLogoAsync(
    string? systemId,
    string svgPath,
    CancellationToken ct
  )
  {
    var cached = Path.Combine(options.LogoCacheDirectory, $"{systemId}.png");
    if (
      File.Exists(cached)
      && File.GetLastWriteTimeUtc(cached) >= File.GetLastWriteTimeUtc(svgPath)
    )
    {
      LogCacheHit(cached);
      return cached;
    }

    return await svgConverter.ConvertSvgAsync(svgPath, cached, ct);
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "ROM path issue: {Issue} - {Path}/{Filename}")]
  private partial void LogRomPathIssue(string issue, string path, string filename = "");

  [LoggerMessage(Level = LogLevel.Debug, Message = "Cover image found: {CoverPath}")]
  private partial void LogCoverFound(string coverPath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Serving cached file: {FilePath}")]
  private partial void LogCacheHit(string filePath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Finding cover for system ID: {SystemId}")]
  private partial void LogFindingSystemLogo(string? systemId);
}
