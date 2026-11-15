using System.Collections.Concurrent;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.CurrentGame;

/// <summary>
/// Handles game-related events. Events identify the system/game; details are
/// fetched from the EmulationStation API, falling back to event args when the
/// API is unavailable.
/// </summary>
/// <param name="device">Current device state.</param>
/// <param name="images">Publisher for cover art and system logos.</param>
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
  /// Game systems fetched from the API, by system ID. Only the descriptive
  /// fields are used, which don't change while ES is running.
  /// </summary>
  private readonly ConcurrentDictionary<string, GameSystem> _systemCache = new(
    StringComparer.Ordinal
  );

  /// <summary>
  /// Parses system ID from a ROM path (<c>/userdata/roms/{systemId}/...</c>).
  /// Only used to look up the game for <c>game-start</c>, which has no system ID.
  /// </summary>
  /// <param name="romPath">Path to parse.</param>
  /// <returns>Batocera system ID.</returns>
  private static string GetSystemIdFromPath(string romPath) =>
    romPath.Split('/').ElementAtOrDefault(3) ?? "unknown";

  /// <summary>
  /// Handles <c>system-selected</c> event.
  /// Sets device state to "idle", sets game system-related attributes, and clears
  /// game details.
  /// <para>
  /// ES never sends this during the screensaver, but sometimes sends it instead
  /// of <c>screensaver-stop</c> when the screensaver is woken, so it also ends
  /// the screensaver.
  /// </para>
  /// </summary>
  /// <param name="args">Event data: system ID.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task HandleSystemSelectedAsync(string[] args, CancellationToken ct)
  {
    var systemId = args[0];
    var system = await GetGameSystemAsync(systemId, ct);

    device.Update(
      DeviceState.Idle,
      a =>
        (
          WithSystem(a, systemId, system) with
          {
            SelectedGame = null,
            Screensaver = false,
          }
        ).WithGame(null)
    );

    await images.PublishSystemLogoAsync(await imageHelper.FindSystemLogoAsync(systemId, ct), ct);
    await images.PublishSelectedGameCoverAsync(null, ct);
  }

  /// <summary>
  /// Handles <c>game-selected</c> event.
  /// Leaves device state as-is and updates game-related attributes.
  /// <para>
  /// While the screensaver runs, ES sends one for each screensaver video; those
  /// update the screensaver game instead of the selected game.
  /// </para>
  /// </summary>
  /// <param name="args">Event data: system ID, ROM path, game title.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task HandleGameSelectedAsync(string[] args, CancellationToken ct)
  {
    var systemId = args[0];
    var romPath = args[1];

    if (device.Attributes.Screensaver)
    {
      await UpdateScreensaverGameAsync(systemId, romPath, args[2], ct);
      return;
    }

    var game = await api.GetGameAsync(systemId, GameId.FromPath(romPath), ct);

    await UpdateGameAsync(DeviceState.Idle, romPath, game, systemId, args[2], ct);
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

    // game-start has no system ID, so look the game up using the system folder
    // from the ROM path, then fall back to whatever ES reports as running.
    var pathSystemId = GetSystemIdFromPath(romPath);
    var game =
      await api.GetGameAsync(pathSystemId, GameId.FromPath(romPath), ct)
      ?? await GetRunningGameAsync(romPath, ct);

    await UpdateGameAsync(
      DeviceState.Playing,
      romPath,
      game,
      game?.GameSystemId ?? pathSystemId,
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
  /// Updates game and system attributes for a selected or started game, then
  /// publishes its cover (selected game, plus current game when playing) and
  /// system logo. A selected game's cover is published after a short delay; see
  /// <see cref="ImagePublisher.ScheduleSelectedGameCover"/>.
  /// </summary>
  /// <param name="state">New device state; <see cref="DeviceState.Playing"/> also sets the current game.</param>
  /// <param name="romPath">Path to the game's ROM.</param>
  /// <param name="game">Game from the API, or null if the API lookup failed.</param>
  /// <param name="systemId">Game system ID.</param>
  /// <param name="fallbackName">Game title from event args, used when <paramref name="game"/> is null.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task UpdateGameAsync(
    DeviceState state,
    string romPath,
    Game? game,
    string systemId,
    string fallbackName,
    CancellationToken ct
  )
  {
    var system = await GetGameSystemAsync(systemId, ct);
    var name = game?.Name ?? fallbackName;
    var isPlaying = state == DeviceState.Playing;

    LogParsedData(romPath, systemId, isPlaying ? name : "not changed", name);

    device.Update(
      state,
      a =>
        (
          WithSystem(a, systemId, system) with
          {
            RomPath = romPath,
            RomFilename = Path.GetFileName(romPath),
            SelectedGame = name,
            CurrentGame = isPlaying ? name : a.CurrentGame,
            LastGameStart = isPlaying ? DateTime.UtcNow : a.LastGameStart,
            // A game can't start from the screensaver, so it has ended even if
            // ES didn't send screensaver-stop.
            Screensaver = !isPlaying && a.Screensaver,
          }
        ).WithGame(game)
    );

    var gameId = game?.Id ?? GameId.FromPath(romPath);
    var logo = await imageHelper.FindSystemLogoAsync(systemId, ct);

    if (!isPlaying)
    {
      // ES sends game-selected for every game the cursor passes while
      // scrolling, so only fetch and publish the cover once it stops.
      images.ScheduleSelectedGameCover(
        token => imageHelper.GetGameCoverAsync(systemId, gameId, token),
        ct
      );
      await images.PublishSystemLogoAsync(logo, ct);
      return;
    }

    var cover = await imageHelper.GetGameCoverAsync(systemId, gameId, ct);

    await Task.WhenAll(
      images.PublishSelectedGameCoverAsync(cover, ct),
      images.PublishCurrentGameCoverAsync(cover, ct),
      images.PublishSystemLogoAsync(logo, ct)
    );
  }

  /// <summary>
  /// Updates the game shown by the screensaver and publishes its cover art and
  /// system logo. Leaves the selected game and device state as-is.
  /// </summary>
  /// <param name="systemId">Game system ID.</param>
  /// <param name="romPath">Path to the game's ROM.</param>
  /// <param name="name">Game title from event args.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task UpdateScreensaverGameAsync(
    string systemId,
    string romPath,
    string name,
    CancellationToken ct
  )
  {
    var system = await GetGameSystemAsync(systemId, ct);

    device.Update(
      null,
      a =>
        a with
        {
          ScreensaverGame = NullIfEmpty(name),
          ScreensaverSystem = NullIfEmpty(system?.Name) ?? systemId,
        }
    );

    var cover = await imageHelper.GetGameCoverAsync(systemId, GameId.FromPath(romPath), ct);
    var logo = await imageHelper.FindSystemLogoAsync(systemId, ct);

    await Task.WhenAll(
      images.PublishScreensaverGameCoverAsync(cover, ct),
      images.PublishScreensaverSystemLogoAsync(logo, ct)
    );
  }

  /// <summary>
  /// Gets a game system from the API, using the cache when it has been fetched before.
  /// </summary>
  /// <param name="systemId">Game system ID.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Game system, or null if the API lookup failed.</returns>
  private async Task<GameSystem?> GetGameSystemAsync(string systemId, CancellationToken ct)
  {
    if (_systemCache.TryGetValue(systemId, out var cached))
      return cached;

    var system = await api.GetGameSystemAsync(systemId, ct);
    if (system is not null)
      _systemCache[systemId] = system;

    return system;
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
  /// Sets system attributes from the API, falling back to the system ID as the
  /// name when the API lookup failed.
  /// </summary>
  /// <param name="a">Attributes to update.</param>
  /// <param name="systemId">Game system ID.</param>
  /// <param name="system">Game system from the API, or null if the lookup failed.</param>
  /// <returns>Updated attributes.</returns>
  private static DeviceAttributes WithSystem(
    DeviceAttributes a,
    string systemId,
    GameSystem? system
  ) =>
    a with
    {
      SystemId = systemId,
      SystemName = NullIfEmpty(system?.Name) ?? systemId,
      SystemManufacturer = NullIfEmpty(system?.Manufacturer),
      SystemHardwareType = NullIfEmpty(system?.HardwareType),
      SystemReleaseYear = system?.ReleaseYear,
    };

  /// <summary>
  /// Returns null for null or blank strings, so unset values are left out of the payload.
  /// </summary>
  /// <param name="value">Value to check.</param>
  /// <returns><paramref name="value"/>, or null if blank.</returns>
  internal static string? NullIfEmpty(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value;

  [LoggerMessage(
    Level = LogLevel.Debug,
    Message = "Parsed data: romPath = {RomPath}, systemId = {SystemId}, currentGame = {CurrentGame}, selectedGame = {SelectedGame}"
  )]
  private partial void LogParsedData(
    string romPath,
    string systemId,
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
