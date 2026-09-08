using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Daemon;

/// <summary>
/// On startup, checks whether an emulator is already running (e.g. the daemon was
/// restarted mid-game) and replays a <c>game-start</c> event so device state and
/// cover art reflect the game already in progress.
/// </summary>
/// <param name="emulatorCheck">Checks for a running emulator process.</param>
/// <param name="gameInfo">Reader for EmulationStation's gamelist snapshot.</param>
/// <param name="dispatcher">Dispatcher to replay the synthesized event through.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class StartupGameCheckWorker(
  EmulatorProcessCheck emulatorCheck,
  GameInfo gameInfo,
  EventDispatcher dispatcher,
  ILogger<StartupGameCheckWorker> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken ct)
  {
    if (!await emulatorCheck.IsEmulatorRunningAsync(ct))
      return;

    var game = gameInfo.Read();
    if (game is null)
    {
      LogEmulatorRunningWithoutGameInfo();
      return;
    }

    LogFoundRunningGame(game.Name);
    await dispatcher.DispatchAsync("game-start", [game.Path, Path.GetFileName(game.Path), game.Name], ct);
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
}
