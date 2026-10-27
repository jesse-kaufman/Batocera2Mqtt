using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.Events;

namespace Batocera2Mqtt.Daemon;

/// <summary>
/// Reconstructs device state on startup by replaying synthesized events for
/// conditions that already exist when the daemon starts: an emulator already
/// running (e.g. the daemon was restarted mid-game) and controllers already
/// connected.
/// </summary>
/// <param name="emulatorCheck">Checks for a running emulator process.</param>
/// <param name="gameInfo">Reader for EmulationStation's game list snapshot.</param>
/// <param name="dispatcher">Dispatcher to replay the synthesized events through.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class StartupStateWorker(
  EmulatorProcessCheck emulatorCheck,
  GameInfo gameInfo,
  EventDispatcher dispatcher,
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
  /// Checks whether an emulator is already running and, if so, replays a
  /// <c>game-start</c> event so device state and cover art reflect the game
  /// already in progress.
  /// </summary>
  /// <param name="stoppingToken">Cancellation token.</param>
  private async Task CheckRunningGameAsync(CancellationToken stoppingToken)
  {
    if (!await emulatorCheck.IsEmulatorRunningAsync(stoppingToken))
      return;

    var game = gameInfo.ReadCurrent();
    if (game is null)
    {
      LogEmulatorRunningWithoutGameInfo();
      return;
    }

    LogFoundRunningGame(game.Name);
    await dispatcher.DispatchAsync(
      "game-start",
      [game.Path, Path.GetFileName(game.Path), game.Name],
      stoppingToken
    );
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
    Message = "Emulator already running for \"{GameName}\" at startup; replaying game-start"
  )]
  private partial void LogFoundRunningGame(string gameName);

  [LoggerMessage(
    Level = LogLevel.Warning,
    Message = "Emulator running at startup but no game list snapshot was found"
  )]
  private partial void LogEmulatorRunningWithoutGameInfo();

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Controller already connected at startup: {DevicePath}"
  )]
  private partial void LogFoundConnectedController(string devicePath);
}
