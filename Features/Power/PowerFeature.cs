using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Features.Power;

public sealed class PowerFeature(DeviceState deviceState) : IFeature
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
  public IReadOnlyList<SensorDefinition> Sensors { get; } = [];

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
    CurrentGame = "None",
    RomFilename = "",
    Screensaver = false,
    SystemId = "None",
    SystemName = "None",
  };

  private DeviceAttributes MaybeSetLastGameEnd(DeviceStatus state) =>
    state == DeviceStatus.Playing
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
    deviceState.UpdateAsync(DeviceStatus.Off, _ => MaybeSetLastGameEnd(deviceState.State), ct);

  /// <summary>
  /// Handles <c>suspend</c>/<c>sleep</c> events.
  /// Sets device status to "sleep" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleSleepAsync(CancellationToken ct) =>
    deviceState.UpdateAsync(DeviceStatus.Sleeping, _ => MaybeSetLastGameEnd(deviceState.State), ct);

  /// <summary>
  /// Handles <c>reboot</c> event. Sets device status to "reboot" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleRebootAsync(CancellationToken ct) =>
    deviceState.UpdateAsync(
      DeviceStatus.Rebooting,
      _ => MaybeSetLastGameEnd(deviceState.State),
      ct
    );

  /// <summary>
  /// Handles <c>resume</c>/<c>wake</c> events. Sets device status to "idle".
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleWakeAsync(CancellationToken ct) =>
    deviceState.UpdateAsync(DeviceStatus.Idle, a => a, ct);
}
