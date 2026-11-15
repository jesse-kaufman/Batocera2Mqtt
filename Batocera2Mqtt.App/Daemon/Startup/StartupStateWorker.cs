using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.Events;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Daemon;

/// <summary>
/// Reconstructs device state on startup by replaying synthesized events for
/// conditions that already exist when the daemon starts: an emulator already
/// running (e.g. the daemon was restarted mid-game), the screensaver already
/// running, and controllers already connected.
/// </summary>
/// <param name="api">EmulationStation API client.</param>
/// <param name="dispatcher">Dispatcher to replay the synthesized events through.</param>
/// <param name="marker">Marker recording whether the screensaver was running before a restart.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class StartupStateWorker(
  EmulationStationApiClient api,
  EventDispatcher dispatcher,
  ScreensaverMarker marker,
  ILogger<StartupStateWorker> logger
) : BackgroundService
{
  private const string JoystickDeviceDirectory = "/dev/input";

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    await CheckRunningGameAsync(stoppingToken);
    await CheckConnectedControllersAsync(stoppingToken);
  }

  /// <summary>
  /// Asks the EmulationStation API for the running game and, if there is one,
  /// replays a <c>game-start</c> event so device state and cover art reflect the
  /// game already in progress. Otherwise, replays <c>screensaver-start</c> if the
  /// screensaver was running before the daemon restarted.
  /// <para>
  /// No retry is needed: a game can't be running without ES, and ES answers the
  /// API while a game runs. If ES isn't up yet, nothing is running and ES will
  /// send its own events once it starts.
  /// </para>
  /// </summary>
  /// <param name="stoppingToken">Cancellation token.</param>
  private async Task CheckRunningGameAsync(CancellationToken stoppingToken)
  {
    var game = await api.GetRunningGameAsync(stoppingToken);

    if (game is not null)
    {
      // game-start clears the screensaver flag, and with it the marker.
      LogFoundRunningGame(game.Name);
      await dispatcher.DispatchAsync(
        "game-start",
        [game.Path, Path.GetFileName(game.Path), game.Name],
        stoppingToken
      );
      return;
    }

    if (!marker.Exists)
      return;

    LogFoundScreensaver();
    await dispatcher.DispatchAsync("screensaver-start", [], stoppingToken);
  }

  /// <summary>
  /// Scans <c>/dev/input/js*</c> for already-connected joysticks and replays a
  /// <c>controller-connected</c> event for each, so device state reflects
  /// controllers that were plugged in before the daemon started.
  /// </summary>
  /// <param name="stoppingToken">Cancellation token.</param>
  private async Task CheckConnectedControllersAsync(CancellationToken stoppingToken)
  {
    if (!Directory.Exists(JoystickDeviceDirectory))
      return;

    var devicePaths = Directory.EnumerateFiles(
      JoystickDeviceDirectory,
      "js*",
      SearchOption.TopDirectoryOnly
    );

    foreach (var devicePath in devicePaths)
    {
      LogFoundConnectedController(devicePath);
      await dispatcher.DispatchAsync("controller-connected", [devicePath], stoppingToken);
    }
  }

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Game already running at startup: \"{GameName}\"; replaying game-start"
  )]
  private partial void LogFoundRunningGame(string gameName);

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Screensaver was running before restart; replaying screensaver-start"
  )]
  private partial void LogFoundScreensaver();

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Controller already connected at startup: {DevicePath}"
  )]
  private partial void LogFoundConnectedController(string devicePath);
}
