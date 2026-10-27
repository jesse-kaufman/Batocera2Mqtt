using System.Collections.Immutable;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Commands;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features;

/// <summary>
/// Handles power-related features.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="device">Current device state.</param>
/// <param name="commandRunner">Runner for configured shell commands.</param>
/// <param name="images">Publisher for cover art and system logos.</param>
/// <param name="logger">Logger instance</param>
public sealed partial class PowerFeature(
  DeviceConfig deviceIdentity,
  Device device,
  CommandRunner commandRunner,
  ImagePublisher images,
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

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "shutdown",
      new DiscoveryButton
      {
        Name = "Shutdown",
        Icon = "mdi:power",
        CommandTopic = deviceIdentity.CommandTopic,
        PayloadPress = "shutdown",
      }
    ),
    Entity.Create(
      "reboot",
      new DiscoveryButton
      {
        Name = "Reboot",
        Icon = "mdi:restart",
        CommandTopic = deviceIdentity.CommandTopic,
        PayloadPress = "reboot",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) =>
    type switch
    {
      BatoceraEvent.Quit => HandleShutdownAsync(stoppingToken),
      BatoceraEvent.Reboot => HandleRebootAsync(stoppingToken),
      BatoceraEvent.Resume => HandleWakeAsync(),
      BatoceraEvent.Shutdown => HandleShutdownAsync(stoppingToken),
      BatoceraEvent.Sleep => HandleSleepAsync(stoppingToken),
      BatoceraEvent.Suspend => HandleSleepAsync(stoppingToken),
      BatoceraEvent.Wake => HandleWakeAsync(),
      _ => Task.CompletedTask,
    };

  /// <inheritdoc />
  public Task HandleCommandAsync(BatoceraCommand command, CancellationToken stoppingToken)
  {
    LogCommandReceived(command);
    return commandRunner.RunAsync(command, stoppingToken);
  }

  /// <summary>
  /// Default attributes reset to for shutdown/reboot.
  /// </summary>
  private readonly DeviceAttributes _defaultAttributes = new()
  {
    ConnectedControllers = ImmutableSortedDictionary<string, string>.Empty,
    CurrentGame = null,
    RomFilename = null,
    Screensaver = false,
    SystemId = null,
    SystemName = null,
  };

  private DeviceAttributes MaybeSetLastGameEnd(DeviceState state) =>
    state == DeviceState.Playing
      ? _defaultAttributes with
      {
        LastGameEnd = DateTime.UtcNow,
      }
      : _defaultAttributes;

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>quit</c>/<c>shutdown</c> events.
  /// Sets device status to "off" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleShutdownAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Off, _ => MaybeSetLastGameEnd(device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>suspend</c>/<c>sleep</c> events.
  /// Sets device status to "sleeping" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleSleepAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Sleeping, _ => MaybeSetLastGameEnd(device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>reboot</c> event. Sets device status to "rebooting" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleRebootAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Rebooting, _ => MaybeSetLastGameEnd(device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>resume</c>/<c>wake</c> events. Sets device status to "idle".
  /// </summary>
  private Task HandleWakeAsync()
  {
    device.Update(DeviceState.Idle, a => a);
    return Task.CompletedTask;
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Power command received: {Command}")]
  private partial void LogCommandReceived(BatoceraCommand command);
}
