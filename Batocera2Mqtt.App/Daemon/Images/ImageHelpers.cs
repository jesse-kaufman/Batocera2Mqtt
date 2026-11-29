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
  /// <param name="platformId">Platform ID of the game.</param>
  /// <param name="gameId">API game ID (see <see cref="GameId.FromPath"/>).</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Cover image, or null when the game has none.</returns>
  public async Task<MediaFile?> GetGameCoverAsync(
    string platformId,
    string gameId,
    CancellationToken ct
  )
  {
    foreach (var mediaType in CoverMediaTypes)
    {
      var media = await api.GetGameMediaAsync(platformId, gameId, mediaType, ct);
      if (media is not null)
      {
        LogCoverFound(platformId, gameId, mediaType);
        return await coverResizer.ResizeAsync(media, ct);
      }
    }

    LogNoCover(platformId, gameId);
    return null;
  }

  /// <summary>
  /// Maximum width and height of resized backdrops, in pixels: larger than covers,
  /// as they fill the width of a dialog.
  /// </summary>
  private const int BackdropMaxSize = 1280;

  /// <summary>
  /// Media types to try for a game backdrop, in order of preference, parsed from
  /// <see cref="AppOptions.BackdropMediaTypes"/> on first use.
  /// </summary>
  private GameMediaType[]? _backdropMediaTypes;

  /// <summary>
  /// Gets a backdrop for a game from the EmulationStation API, trying each type in
  /// <see cref="AppOptions.BackdropMediaTypes"/> and returning the first one found,
  /// resized by <see cref="CoverResizer"/>.
  /// </summary>
  /// <param name="platformId">Platform ID of the game.</param>
  /// <param name="gameId">API game ID (see <see cref="GameId.FromPath"/>).</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Backdrop, or null when the game has none of the media types.</returns>
  public async Task<Backdrop?> GetGameBackdropAsync(
    string platformId,
    string gameId,
    CancellationToken ct
  )
  {
    _backdropMediaTypes ??= ParseMediaTypes(options.BackdropMediaTypes);

    foreach (var mediaType in _backdropMediaTypes)
    {
      var media = await api.GetGameMediaAsync(platformId, gameId, mediaType, ct);
      if (media is not null)
      {
        LogBackdropFound(platformId, gameId, mediaType);
        var image = await coverResizer.ResizeAsync(media, BackdropMaxSize, ct);
        return new Backdrop(image, GetBackdropSource(mediaType));
      }
    }

    LogNoBackdrop(platformId, gameId);
    return null;
  }

  /// <summary>
  /// Parses a comma-separated list of media type names, skipping (and logging) any
  /// that aren't media types.
  /// </summary>
  /// <param name="value">Names, e.g. <c>FanArt,Image,TitleShot</c>; case doesn't matter.</param>
  /// <returns>Media types, in the order given.</returns>
  internal GameMediaType[] ParseMediaTypes(string value)
  {
    var types = new List<GameMediaType>();
    foreach (
      var name in value.Split(
        ',',
        StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
      )
    )
    {
      if (Enum.TryParse<GameMediaType>(name, ignoreCase: true, out var type))
        types.Add(type);
      else
        LogUnknownMediaType(name);
    }

    return [.. types];
  }

  /// <summary>
  /// Gets the name a backdrop's media type is published as in the
  /// <c>backdrop_source</c> attribute.
  /// </summary>
  /// <param name="mediaType">Media type the backdrop was taken from.</param>
  /// <returns>Source name, e.g. <c>screenshot</c> for <see cref="GameMediaType.Image"/>.</returns>
  internal static string GetBackdropSource(GameMediaType mediaType) =>
    mediaType switch
    {
      GameMediaType.Image => "screenshot",
      _ => mediaType.ToString().ToLowerInvariant(),
    };

  /// <summary>
  /// Looks for a platform logo in the configured theme's logo directory. Themes
  /// ship mostly SVG, which Home Assistant renders less reliably than PNG, so an
  /// SVG is converted once and cached.
  /// </summary>
  /// <param name="platformId">Platform ID, or null when unknown.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to a PNG logo, or null when the theme has none.</returns>
  public async Task<string?> FindPlatformLogoAsync(string? platformId, CancellationToken ct)
  {
    LogFindingPlatformLogo(platformId);
    if (string.IsNullOrWhiteSpace(platformId) || !Directory.Exists(options.PlatformLogoDirectory))
      return null;

    // Guard against a platform ID that could escape the logo directory.
    if (
      platformId.Contains('/', StringComparison.Ordinal)
      || platformId.Contains("..", StringComparison.Ordinal)
    )
      return null;

    var sourceLogo = GetPlatformLogoPath(platformId);
    if (sourceLogo is null)
      return null;

    // Return path to PNGs as they are.
    if (sourceLogo.EndsWith("png"))
      return sourceLogo;

    // Convert and cache SVGs
    return await ConvertSvgPlatformLogoAsync(platformId, sourceLogo, ct);
  }

  /// <summary>
  /// Gets path to platform logo, whether PNG or SVG.
  /// </summary>
  /// <param name="platformId">Platform ID.</param>
  /// <returns>Path to logo or null if none found.</returns>
  private string? GetPlatformLogoPath(string? platformId)
  {
    // Prefer SVG logo over PNG
    foreach (var ext in (string[])["svg", "png"])
    {
      // Prefer white text logo
      var logo = Path.Combine(options.PlatformLogoDirectory, $"{platformId}-w.{ext}");
      if (File.Exists(logo))
        return logo;

      // Fall back to base logo
      logo = Path.Combine(options.PlatformLogoDirectory, $"{platformId}.{ext}");
      if (File.Exists(logo))
        return logo;
    }

    return null;
  }

  /// <summary>
  /// Tries to get platform logo from SVG source with cache.
  /// <para>
  /// Returns path to cached PNG if found. If no cache,
  /// checks for <c>{platformId}-w.svg</c> or <c>{platformId}.svg</c> in logos directory and converts
  /// to PNG if found. If not found or conversion fails, null is returned.
  /// </para>
  /// </summary>
  /// <param name="platformId">Platform ID.</param>
  /// <param name="svgPath">Path to source SVG.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to cached PNG; null if not found or conversion failed.</returns>
  private async Task<string?> ConvertSvgPlatformLogoAsync(
    string? platformId,
    string svgPath,
    CancellationToken ct
  )
  {
    // canvas size in the name, so logos cached at an older size are converted again
    var cached = Path.Combine(
      options.LogoCacheDirectory,
      $"{platformId}-{SvgConverter.LogoWidth}x{SvgConverter.LogoHeight}.png"
    );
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
    Message = "Cover found for {PlatformId}/{GameId}: {MediaType}"
  )]
  private partial void LogCoverFound(string platformId, string gameId, GameMediaType mediaType);

  [LoggerMessage(Level = LogLevel.Debug, Message = "No cover found for {PlatformId}/{GameId}")]
  private partial void LogNoCover(string platformId, string gameId);

  [LoggerMessage(
    Level = LogLevel.Debug,
    Message = "Backdrop found for {PlatformId}/{GameId}: {MediaType}"
  )]
  private partial void LogBackdropFound(string platformId, string gameId, GameMediaType mediaType);

  [LoggerMessage(Level = LogLevel.Debug, Message = "No backdrop found for {PlatformId}/{GameId}")]
  private partial void LogNoBackdrop(string platformId, string gameId);

  [LoggerMessage(
    Level = LogLevel.Warning,
    Message = "Ignoring unknown media type in BackdropMediaTypes: {Name}"
  )]
  private partial void LogUnknownMediaType(string name);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Serving cached file: {FilePath}")]
  private partial void LogCacheHit(string filePath);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Finding logo for platform ID: {PlatformId}")]
  private partial void LogFindingPlatformLogo(string? platformId);
}
