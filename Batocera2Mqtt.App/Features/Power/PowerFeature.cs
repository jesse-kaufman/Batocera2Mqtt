using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Commands;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.Power;

/// <summary>
/// Handles power-related features.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="commandRunner">Runner for configured shell commands.</param>
/// <param name="eventHandlers">Event handlers for power events.</param>
/// <param name="logger">Logger instance</param>
public sealed partial class PowerFeature(
  DeviceConfig deviceIdentity,
  CommandRunner commandRunner,
  PowerEventHandlers eventHandlers,
  ILogger<PowerFeature> logger
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.Quit, // EmulationStation exit
      BatoceraEvent.Reboot,
      BatoceraEvent.Resume,
      BatoceraEvent.Shutdown, // System shutdown
      BatoceraEvent.Sleep,
      BatoceraEvent.Suspend,
      BatoceraEvent.Wake,
    };

  /// <inheritdoc />
  public IReadOnlySet<BatoceraCommand> Commands { get; } =
    new HashSet<BatoceraCommand> { BatoceraCommand.Shutdown, BatoceraCommand.Reboot };

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) =>
    type switch
    {
      BatoceraEvent.Quit => eventHandlers.HandleQuitAsync(stoppingToken),
      BatoceraEvent.Reboot => eventHandlers.HandleRebootAsync(stoppingToken),
      BatoceraEvent.Resume => eventHandlers.HandleWakeAsync(),
      BatoceraEvent.Shutdown => eventHandlers.HandleShutdownAsync(stoppingToken),
      BatoceraEvent.Sleep => eventHandlers.HandleSleepAsync(stoppingToken),
      BatoceraEvent.Suspend => eventHandlers.HandleSleepAsync(stoppingToken),
      BatoceraEvent.Wake => eventHandlers.HandleWakeAsync(),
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
    return commandRunner.RunAsync(command, stoppingToken);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Power command received: {Command}")]
  private partial void LogCommandReceived(BatoceraCommand command);
}
