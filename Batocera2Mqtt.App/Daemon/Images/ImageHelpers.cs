using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Daemon.Images;

public partial class ImageHelpers(
  AppOptions options,
  EmulationStationApiClient api,
  SvgConverter svgConverter,
  CoverResizer coverResizer,
  ILogger<ImageHelpers> logger
)
{
  /// <summary>
  /// Media types to try for a game cover, in order of preference.
  /// </summary>
  private static readonly GameMediaType[] CoverMediaTypes =
  [
    GameMediaType.Thumbnail,
    GameMediaType.Image,
    GameMediaType.BoxArt,
  ];

  /// <summary>
  /// Gets cover art for a game from the EmulationStation API, trying each type
  /// in <see cref="CoverMediaTypes"/> and returning the first one found, resized
  /// by <see cref="CoverResizer"/>.
  /// </summary>
  /// <param name="systemId">Game system ID of the game.</param>
  /// <param name="gameId">API game ID (see <see cref="GameId.FromPath"/>).</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Cover image, or null when the game has none.</returns>
  public async Task<MediaFile?> GetGameCoverAsync(
    string systemId,
    string gameId,
    CancellationToken ct
  )
  {
    foreach (var mediaType in CoverMediaTypes)
    {
      var media = await api.GetGameMediaAsync(systemId, gameId, mediaType, ct);
      if (media is not null)
      {
        LogCoverFound(systemId, gameId, mediaType);
        return await coverResizer.ResizeAsync(media, ct);
      }
    }

    LogNoCover(systemId, gameId);
    return null;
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

  [LoggerMessage(
    Level = LogLevel.Debug,
    Message = "Cover found for {SystemId}/{GameId}: {MediaType}"
  )]
  private partial void LogCoverFound(string systemId, string gameId, GameMediaType mediaType);

  [LoggerMessage(Level = LogLevel.Debug, Message = "No cover found for {SystemId}/{GameId}")]
  private partial void LogNoCover(string systemId, string gameId);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Serving cached file: {FilePath}")]
  private partial void LogCacheHit(string filePath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Finding cover for system ID: {SystemId}")]
  private partial void LogFindingSystemLogo(string? systemId);
}
