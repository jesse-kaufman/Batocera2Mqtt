using System.Collections.Concurrent;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.CurrentGame;

/// <summary>
/// Handles game-related events. Events identify the platform/game; details are
/// fetched from the EmulationStation API, falling back to event args when the
/// API is unavailable.
/// </summary>
/// <param name="device">Current device state.</param>
/// <param name="images">Publisher for cover art, backdrops and platform logos.</param>
/// <param name="api">EmulationStation API client.</param>
/// <param name="imageHelper">Image utility class.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class CurrentGameEventHandlers(
  Device device,
  ImagePublisher images,
  EmulationStationApiClient api,
  ImageHelpers imageHelper,
  ILogger<CurrentGameFeature> logger
)
{
  /// <summary>
  /// Platforms fetched from the API, by platform ID. Descriptive fields don't
  /// change while ES is running; game counts can (favorites, last played), so
  /// <c>system-selected</c> refreshes the entry.
  /// </summary>
  private readonly ConcurrentDictionary<string, GameSystem> _platformCache = new(
    StringComparer.Ordinal
  );

  /// <summary>
  /// Parses platform ID from a ROM path (<c>/userdata/roms/{platformId}/...</c>).
  /// Only used to look up the game for <c>game-start</c>, which has no platform ID.
  /// </summary>
  /// <param name="romPath">Path to parse.</param>
  /// <returns>Platform ID.</returns>
  private static string GetPlatformIdFromPath(string romPath) =>
    romPath.Split('/').ElementAtOrDefault(3) ?? "unknown";

  /// <summary>
  /// Handles <c>system-selected</c> event.
  /// Sets device state to "idle", sets platform-related attributes, and clears
  /// game details.
  /// <para>
  /// ES never sends this during the screensaver, but sometimes sends it instead
  /// of <c>screensaver-stop</c> when the screensaver is woken, so it also ends
  /// the screensaver.
  /// </para>
  /// </summary>
  /// <param name="args">Event data: platform ID.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task HandlePlatformSelectedAsync(string[] args, CancellationToken ct)
  {
    var platformId = args[0];
    var platform = await GetPlatformAsync(platformId, ct, refresh: true);

    device.Update(
      DeviceState.Idle,
      a =>
        (
          WithPlatform(a, platformId, platform) with
          {
            SelectedGame = null,
            SelectedCustomCollection = null,
            Screensaver = false,
          }
        ).WithGame(null)
    );

    await images.PublishPlatformLogoAsync(
      platformId,
      await imageHelper.FindPlatformLogoAsync(platformId, ct),
      ct
    );
    await images.PublishSelectedGameAsync(null, null, ct);
  }

  /// <summary>
  /// Handles <c>game-selected</c> event.
  /// Leaves device state as-is and updates game-related attributes.
  /// <para>
  /// While the screensaver runs, ES sends one for each screensaver video; those
  /// update the screensaver game instead of the selected game.
  /// </para>
  /// </summary>
  /// <param name="args">Event data: platform ID, ROM path, game title.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task HandleGameSelectedAsync(string[] args, CancellationToken ct)
  {
    var platformId = args[0];
    var romPath = args[1];

    if (device.Attributes.Screensaver)
    {
      await UpdateScreensaverGameAsync(platformId, romPath, args[2], ct);
      return;
    }

    if (IsCustomCollection(romPath))
    {
      await HandleCustomCollectionSelectedAsync(args[2], ct);
      return;
    }

    var game = await api.GetGameAsync(platformId, GameId.FromPath(romPath), ct);

    await UpdateGameAsync(DeviceState.Idle, romPath, game, platformId, args[2], ct);
  }

  /// <summary>
  /// Whether a <c>game-selected</c> event is for a custom collection rather than a game.
  /// Inside the <c>collections</c> group, ES lists each custom collection as an entry
  /// whose platform, ROM path and name are all the collection's name (e.g.
  /// <c>LEGO|LEGO|LEGO</c>), so its "ROM path" isn't a path.
  /// </summary>
  /// <param name="romPath">ROM path from the event.</param>
  /// <returns>True if the entry is a custom collection.</returns>
  internal static bool IsCustomCollection(string romPath) => !romPath.StartsWith('/');

  /// <summary>
  /// Platform ID of the group ES lists custom collections in.
  /// </summary>
  private const string CustomCollectionsGroupId = "collections";

  /// <summary>
  /// Handles a custom collection being selected while browsing the <c>collections</c>
  /// group: the platform is set to the group, no game is selected, and the
  /// collection's name is set as the selected collection.
  /// <para>
  /// The platform is set explicitly because backing out of a custom collection's
  /// game list sends only this event, not <c>system-selected</c>, so the platform
  /// would otherwise stay that of the last game selected inside the collection.
  /// </para>
  /// </summary>
  /// <param name="name">Custom collection name.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleCustomCollectionSelectedAsync(string name, CancellationToken ct)
  {
    var platform = await GetPlatformAsync(CustomCollectionsGroupId, ct);

    device.Update(
      DeviceState.Idle,
      a =>
        (
          WithPlatform(a, CustomCollectionsGroupId, platform) with
          {
            RomPath = null,
            RomFilename = null,
            SelectedGame = null,
            SelectedCustomCollection = name,
            Screensaver = false,
          }
        ).WithGame(null)
    );

    // Unchanged while scrolling the collections list, so only published on backing out.
    await images.PublishPlatformLogoAsync(
      CustomCollectionsGroupId,
      await imageHelper.FindPlatformLogoAsync(CustomCollectionsGroupId, ct),
      ct
    );
    // Custom collections have no cover or backdrop; also cancels images still pending
    // from a game.
    await images.PublishSelectedGameAsync(null, null, ct);
  }

  /// <summary>
  /// Handles <c>game-start</c> event.
  /// Sets device state to "playing", updates game-related attributes,
  /// and sets last game start time.
  /// </summary>
  /// <param name="args">Event data: ROM path, ROM filename, game title.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task HandleGameStartAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];

    // game-start has no platform ID, so look the game up using the platform folder
    // from the ROM path, then fall back to whatever ES reports as running.
    var pathPlatformId = GetPlatformIdFromPath(romPath);
    var game =
      await api.GetGameAsync(pathPlatformId, GameId.FromPath(romPath), ct)
      ?? await GetRunningGameAsync(romPath, ct);

    await UpdateGameAsync(
      DeviceState.Playing,
      romPath,
      game,
      game?.GameSystemId ?? pathPlatformId,
      args[2],
      ct
    );
  }

  /// <summary>
  /// Handles <c>game-end</c> event.
  /// Sets device state to "idle", nulls game-related attributes, and sets
  /// last game end time.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleGameEndAsync(CancellationToken ct)
  {
    LogParsedData("null", "not changed", "null", "not changed");

    device.Update(
      DeviceState.Idle,
      a =>
        a with
        {
          RomPath = null,
          RomFilename = null,
          CurrentGame = null,
          LastGameEnd = DateTime.UtcNow,
        }
    );

    return images.PublishCurrentGameCoverAsync(null, ct);
  }

  /// <summary>
  /// Updates game and platform attributes for a selected or started game, then
  /// publishes its cover (selected game, plus current game when playing), backdrop
  /// and platform logo. A selected game's cover and backdrop are published after a
  /// short delay; see <see cref="ImagePublisher.ScheduleSelectedGame"/>.
  /// </summary>
  /// <param name="state">New device state; <see cref="DeviceState.Playing"/> also sets the current game.</param>
  /// <param name="romPath">Path to the game's ROM.</param>
  /// <param name="game">Game from the API, or null if the API lookup failed.</param>
  /// <param name="platformId">Platform ID.</param>
  /// <param name="fallbackName">Game title from event args, used when <paramref name="game"/> is null.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task UpdateGameAsync(
    DeviceState state,
    string romPath,
    Game? game,
    string platformId,
    string fallbackName,
    CancellationToken ct
  )
  {
    var platform = await GetPlatformAsync(platformId, ct);
    var name = game?.Name ?? fallbackName;
    var isPlaying = state == DeviceState.Playing;

    LogParsedData(romPath, platformId, isPlaying ? name : "not changed", name);

    device.Update(
      state,
      a =>
        (
          WithPlatform(a, platformId, platform) with
          {
            RomPath = romPath,
            RomFilename = Path.GetFileName(romPath),
            SelectedGame = name,
            SelectedCustomCollection = null,
            CurrentGame = isPlaying ? name : a.CurrentGame,
            LastGameStart = isPlaying ? DateTime.UtcNow : a.LastGameStart,
            // A game can't start from the screensaver, so it has ended even if
            // ES didn't send screensaver-stop.
            Screensaver = !isPlaying && a.Screensaver,
          }
        ).WithGame(game)
    );

    var gameId = game?.Id ?? GameId.FromPath(romPath);
    var logo = await imageHelper.FindPlatformLogoAsync(platformId, ct);

    if (!isPlaying)
    {
      // ES sends game-selected for every game the cursor passes while
      // scrolling, so only fetch and publish the cover and backdrop once it stops.
      images.ScheduleSelectedGame(
        token => imageHelper.GetGameCoverAsync(platformId, gameId, token),
        token => imageHelper.GetGameBackdropAsync(platformId, gameId, token),
        ct
      );
      await images.PublishPlatformLogoAsync(platformId, logo, ct);
      return;
    }

    // Both fetches start before either is awaited, so they run together.
    var coverTask = imageHelper.GetGameCoverAsync(platformId, gameId, ct);
    var backdropTask = imageHelper.GetGameBackdropAsync(platformId, gameId, ct);
    var cover = await coverTask;
    var backdrop = await backdropTask;

    await Task.WhenAll(
      images.PublishSelectedGameAsync(cover, backdrop, ct),
      images.PublishCurrentGameCoverAsync(cover, ct),
      images.PublishPlatformLogoAsync(platformId, logo, ct)
    );
  }

  /// <summary>
  /// Updates the game shown by the screensaver and publishes its cover art,
  /// backdrop and platform logo. Leaves the selected game and device state as-is.
  /// </summary>
  /// <param name="platformId">Platform ID.</param>
  /// <param name="romPath">Path to the game's ROM.</param>
  /// <param name="name">Game title from event args.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task UpdateScreensaverGameAsync(
    string platformId,
    string romPath,
    string name,
    CancellationToken ct
  )
  {
    var platform = await GetPlatformAsync(platformId, ct);
    var gameId = GameId.FromPath(romPath);
    var game = await api.GetGameAsync(platformId, gameId, ct);

    device.Update(
      null,
      a =>
        a with
        {
          ScreensaverGame = NullIfEmpty(game?.Name) ?? NullIfEmpty(name),
          ScreensaverPlatform = GetPlatformName(platformId, platform),
          ScreensaverDetails = GetScreensaverDetails(game, platform),
        }
    );

    var coverTask = imageHelper.GetGameCoverAsync(platformId, gameId, ct);
    var backdropTask = imageHelper.GetGameBackdropAsync(platformId, gameId, ct);
    var logo = await imageHelper.FindPlatformLogoAsync(platformId, ct);
    var cover = await coverTask;
    var backdrop = await backdropTask;

    await Task.WhenAll(
      images.PublishScreensaverGameCoverAsync(cover, ct),
      images.PublishScreensaverBackdropAsync(backdrop, ct),
      images.PublishScreensaverPlatformLogoAsync(logo, ct)
    );
  }

  /// <summary>
  /// Gets details of the screensaver's game and its platform for the
  /// <c>screensaver_details</c> attribute.
  /// </summary>
  /// <param name="game">Game from the API, or null if the lookup failed.</param>
  /// <param name="platform">Platform from the API, or null if the lookup failed.</param>
  /// <returns>Details, or null when neither lookup succeeded.</returns>
  internal static ScreensaverDetails? GetScreensaverDetails(Game? game, GameSystem? platform) =>
    game is null && platform is null
      ? null
      : new ScreensaverDetails
      {
        Description = NullIfEmpty(game?.Description),
        Genre = NullIfEmpty(game?.Genre),
        Developer = NullIfEmpty(game?.Developer),
        Publisher = NullIfEmpty(game?.Publisher),
        Family = NullIfEmpty(game?.Family),
        Players = NullIfEmpty(game?.Players),
        ReleaseDate = game?.ReleaseDate is { } released ? DateOnly.FromDateTime(released) : null,
        Rating = game?.Rating > 0 ? game.Rating : null,
        Favorite = game?.Favorite,
        PlayCount = game?.PlayCount,
        LastPlayed = game?.LastPlayed,
        PlayTime = game?.TotalPlayTime,
        PlatformManufacturer = NullIfEmpty(platform?.Manufacturer),
        PlatformHardwareType = NullIfEmpty(platform?.HardwareType),
        PlatformReleaseYear = platform?.ReleaseYear,
      };

  /// <summary>
  /// Gets a platform from the API, using the cache when it has been fetched before.
  /// </summary>
  /// <param name="platformId">Platform ID.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <param name="refresh">Fetch from the API even when cached, for a current game count.</param>
  /// <returns>Platform (the cached one if a refresh failed), or null if the API lookup failed.</returns>
  private async Task<GameSystem?> GetPlatformAsync(
    string platformId,
    CancellationToken ct,
    bool refresh = false
  )
  {
    var hasCached = _platformCache.TryGetValue(platformId, out var cached);
    if (hasCached && !refresh)
      return cached;

    var platform = await api.GetGameSystemAsync(platformId, ct);
    if (platform is null)
      return cached;

    _platformCache[platformId] = platform;
    return platform;
  }

  /// <summary>
  /// Gets the running game from the API, if it is the game at <paramref name="romPath"/>.
  /// </summary>
  /// <param name="romPath">Path to the started game's ROM.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Running game, or null if none is running or it is a different game.</returns>
  private async Task<Game?> GetRunningGameAsync(string romPath, CancellationToken ct)
  {
    var running = await api.GetRunningGameAsync(ct);
    return running?.Path == romPath ? running : null;
  }

  /// <summary>
  /// Sets platform attributes from the API, falling back to the platform ID as the
  /// name when the API lookup failed.
  /// </summary>
  /// <param name="a">Attributes to update.</param>
  /// <param name="platformId">Platform ID.</param>
  /// <param name="platform">Platform from the API, or null if the lookup failed.</param>
  /// <returns>Updated attributes.</returns>
  private static DeviceAttributes WithPlatform(
    DeviceAttributes a,
    string platformId,
    GameSystem? platform
  ) =>
    a with
    {
      PlatformId = platformId,
      PlatformName = GetPlatformName(platformId, platform),
      PlatformManufacturer = NullIfEmpty(platform?.Manufacturer),
      PlatformHardwareType = NullIfEmpty(platform?.HardwareType),
      PlatformReleaseYear = platform?.ReleaseYear,
      PlatformGameCount = platform?.VisibleGameCount,
    };

  /// <summary>
  /// Gets a platform's display name: its full name from the API, or the platform ID
  /// when the lookup failed. Collections' names are all lowercase in the API (e.g.
  /// <c>last played</c>), so their first letter is capitalized (<c>Last played</c>).
  /// </summary>
  /// <param name="platformId">Platform ID.</param>
  /// <param name="platform">Platform from the API, or null if the lookup failed.</param>
  /// <returns>Display name.</returns>
  internal static string GetPlatformName(string platformId, GameSystem? platform)
  {
    var name = NullIfEmpty(platform?.Name) ?? platformId;
    return platform?.IsCollection == true ? char.ToUpperInvariant(name[0]) + name[1..] : name;
  }

  /// <summary>
  /// Returns null for null or blank strings, so unset values are left out of the payload.
  /// </summary>
  /// <param name="value">Value to check.</param>
  /// <returns><paramref name="value"/>, or null if blank.</returns>
  internal static string? NullIfEmpty(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value;

  [LoggerMessage(
    Level = LogLevel.Debug,
    Message = "Parsed data: romPath = {RomPath}, platformId = {PlatformId}, currentGame = {CurrentGame}, selectedGame = {SelectedGame}"
  )]
  private partial void LogParsedData(
    string romPath,
    string platformId,
    string currentGame,
    string selectedGame
  );
}

/// <summary>
/// Extensions for setting game details on <see cref="DeviceAttributes"/>.
/// </summary>
internal static class GameAttributeExtensions
{
  /// <summary>
  /// Sets game detail attributes from an API game, or clears them when
  /// <paramref name="game"/> is null.
  /// </summary>
  /// <param name="a">Attributes to update.</param>
  /// <param name="game">Game from the API, or null.</param>
  /// <returns>Updated attributes.</returns>
  public static DeviceAttributes WithGame(this DeviceAttributes a, Game? game) =>
    a with
    {
      GameDescription = CurrentGameEventHandlers.NullIfEmpty(game?.Description),
      GameGenre = CurrentGameEventHandlers.NullIfEmpty(game?.Genre),
      GameDeveloper = CurrentGameEventHandlers.NullIfEmpty(game?.Developer),
      GamePublisher = CurrentGameEventHandlers.NullIfEmpty(game?.Publisher),
      GameFamily = CurrentGameEventHandlers.NullIfEmpty(game?.Family),
      GamePlayers = CurrentGameEventHandlers.NullIfEmpty(game?.Players),
      GameReleaseDate = game?.ReleaseDate is { } released ? DateOnly.FromDateTime(released) : null,
      GameRating = game?.Rating > 0 ? game.Rating : null,
      GameFavorite = game?.Favorite,
      GamePlayCount = game?.PlayCount,
      GameLastPlayed = game?.LastPlayed,
      GamePlayTime = game?.TotalPlayTime,
    };
}
