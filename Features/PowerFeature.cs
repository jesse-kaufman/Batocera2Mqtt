using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features;

/// <summary>
/// Handles power-related features.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="device">Current device state.</param>
/// <param name="commands">Runner for configured shell commands.</param>
/// <param name="logger">Logger instance</param>
public sealed partial class PowerFeature(
  DeviceIdentity deviceIdentity,
  Device device,
  CommandRunner commands,
  ILogger<PowerFeature> logger
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.Quit,
      BatoceraEvent.Reboot,
      BatoceraEvent.Resume,
      BatoceraEvent.Shutdown,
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
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.Quit => HandleShutdownAsync(),
      BatoceraEvent.Reboot => HandleRebootAsync(),
      BatoceraEvent.Resume => HandleWakeAsync(),
      BatoceraEvent.Shutdown => HandleShutdownAsync(),
      BatoceraEvent.Sleep => HandleSleepAsync(),
      BatoceraEvent.Suspend => HandleSleepAsync(),
      BatoceraEvent.Wake => HandleWakeAsync(),
      _ => Task.CompletedTask,
    };

  /// <inheritdoc />
  public Task HandleCommandAsync(BatoceraCommand command, CancellationToken ct)
  {
    LogCommandReceived(command);
    return commands.RunAsync(command, ct);
  }

  /// <summary>
  /// Default attributes reset to for shutdown/reboot.
  /// </summary>
  private readonly DeviceAttributes _defaultAttributes = new()
  {
    ConnectedControllers = [],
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
  /// Sets device status to "shutdown" and resets attributes.
  /// </summary>
  private Task HandleShutdownAsync()
  {
    device.Update(DeviceState.Off, _ => MaybeSetLastGameEnd(device.State));
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>suspend</c>/<c>sleep</c> events.
  /// Sets device status to "sleep" and resets attributes.
  /// </summary>
  private Task HandleSleepAsync()
  {
    device.Update(DeviceState.Sleeping, _ => MaybeSetLastGameEnd(device.State));
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>reboot</c> event. Sets device status to "reboot" and resets attributes.
  /// </summary>
  private Task HandleRebootAsync()
  {
    device.Update(DeviceState.Rebooting, _ => MaybeSetLastGameEnd(device.State));
    return Task.CompletedTask;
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
