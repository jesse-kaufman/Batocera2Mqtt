using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

/// <summary>
/// Handles game-related events/commands.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="esClient">EmulationStation API client.</param>
/// <param name="eventHandlers">Event handlers for current game events.</param>
/// <param name="logger">Logger.</param>
public sealed partial class CurrentGameFeature(
  DeviceConfig deviceIdentity,
  EmulationStationApiClient esClient,
  CurrentGameEventHandlers eventHandlers,
  ILogger<CurrentGameFeature> logger
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.GameStart,
      BatoceraEvent.GameEnd,
      BatoceraEvent.GameSelected,
      BatoceraEvent.SystemSelected,
    };

  /// <inheritdoc />
  public IReadOnlySet<BatoceraCommand> Commands { get; } =
    new HashSet<BatoceraCommand> { BatoceraCommand.Quit };

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) =>
    type switch
    {
      BatoceraEvent.GameStart => eventHandlers.HandleGameStartAsync(data, stoppingToken),
      BatoceraEvent.GameEnd => eventHandlers.HandleGameEndAsync(stoppingToken),
      BatoceraEvent.GameSelected => eventHandlers.HandleGameSelectedAsync(data, stoppingToken),
      BatoceraEvent.SystemSelected => eventHandlers.HandlePlatformSelectedAsync(
        data,
        stoppingToken
      ),
      _ => Task.CompletedTask,
    };

  /// <inheritdoc />
  public Task HandleCommandAsync(
    BatoceraCommand command,
    string? argument,
    CancellationToken stoppingToken
  )
  {
    LogCommandReceived(command);
    return esClient.QuitGameAsync(stoppingToken);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Game command received: {Command}")]
  private partial void LogCommandReceived(BatoceraCommand command);
}
