using System.Collections.Immutable;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.Power;

/// <summary>
/// Handles power-related features.
/// </summary>
/// <param name="device">Current device state.</param>
/// <param name="images">Publisher for cover art and platform logos.</param>
/// <param name="logger">Logger instance</param>
public sealed partial class PowerEventHandlers(
  Device device,
  ImagePublisher images,
  ILogger<PowerEventHandlers> logger
)
{
  /// <summary>
  /// Handles <c>quit</c>/<c>shutdown</c> events.
  /// Sets device status to "off" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleShutdownAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Off, _ => MaybeSetLastGameEnd(device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>suspend</c>/<c>sleep</c> events.
  /// Sets device status to "sleeping" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleSleepAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Sleeping, _ => MaybeSetLastGameEnd(device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>reboot</c> event. Sets device status to "rebooting" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleRebootAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Rebooting, _ => MaybeSetLastGameEnd(device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>resume</c>/<c>wake</c> events. Sets device status to "idle".
  /// </summary>
  public Task HandleWakeAsync()
  {
    device.Update(DeviceState.Idle, a => a);
    return Task.CompletedTask;
  }

  //
  // --- Private Helpers
  //

  /// <summary>
  /// Default attributes reset to for shutdown/reboot.
  /// </summary>
  private readonly DeviceAttributes _defaultAttributes = new()
  {
    ConnectedControllers = ImmutableSortedDictionary<string, string>.Empty,
    CurrentGame = null,
    RomFilename = null,
    Screensaver = false,
    PlatformId = null,
    PlatformName = null,
  };

  /// <summary>
  /// Sets last game end if current state is <see cref="DeviceState.Playing"/>.
  /// </summary>
  /// <param name="state">Current device state.</param>
  /// <returns>Copy of <paramref name="state"/> with last game possibly set.<returns>
  private DeviceAttributes MaybeSetLastGameEnd(DeviceState state) =>
    state == DeviceState.Playing
      ? _defaultAttributes with
      {
        LastGameEnd = DateTime.UtcNow,
      }
      : _defaultAttributes;

  [LoggerMessage(Level = LogLevel.Information, Message = "Power command received: {Command}")]
  private partial void LogCommandReceived(BatoceraCommand command);
}
