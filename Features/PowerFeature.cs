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
public sealed class PowerFeature(DeviceIdentity deviceIdentity, Device device) : IFeature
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
      BatoceraEvent.Quit => HandleShutdownAsync(args, ct),
      BatoceraEvent.Reboot => HandleRebootAsync(ct),
      BatoceraEvent.Resume => HandleWakeAsync(ct),
      BatoceraEvent.Shutdown => HandleShutdownAsync(args, ct),
      BatoceraEvent.Sleep => HandleSleepAsync(ct),
      BatoceraEvent.Suspend => HandleSleepAsync(ct),
      BatoceraEvent.Wake => HandleWakeAsync(ct),
      _ => Task.CompletedTask,
    };

  private readonly DeviceAttributes _defaultAttributes = new()
  {
    ConnectedControllers = [],
    ControllerCount = 0,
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
  /// <param name="_">Ignored</param>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleShutdownAsync(string[] _, CancellationToken ct) =>
    device.UpdateAsync(DeviceState.Off, _ => MaybeSetLastGameEnd(device.State), ct);

  /// <summary>
  /// Handles <c>suspend</c>/<c>sleep</c> events.
  /// Sets device status to "sleep" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleSleepAsync(CancellationToken ct) =>
    device.UpdateAsync(DeviceState.Sleeping, _ => MaybeSetLastGameEnd(device.State), ct);

  /// <summary>
  /// Handles <c>reboot</c> event. Sets device status to "reboot" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleRebootAsync(CancellationToken ct) =>
    device.UpdateAsync(DeviceState.Rebooting, _ => MaybeSetLastGameEnd(device.State), ct);

  /// <summary>
  /// Handles <c>resume</c>/<c>wake</c> events. Sets device status to "idle".
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleWakeAsync(CancellationToken ct) =>
    device.UpdateAsync(DeviceState.Idle, a => a, ct);
}
