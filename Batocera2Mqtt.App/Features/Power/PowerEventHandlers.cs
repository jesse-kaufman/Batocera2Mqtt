using System.Collections.Immutable;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;
using Batocera2Mqtt.Features.CurrentGame;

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
  /// Handles <c>shutdown</c> event.
  /// Sets device status to "off" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleShutdownAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Off, a => Reset(a, device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>quit</c> event (EmulationStation exited). Sets device status to "idle"
  /// and clears session attributes, but keeps connected controllers.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleQuitAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Idle, a => ResetSession(a, device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>suspend</c>/<c>sleep</c> events.
  /// Sets device status to "sleeping" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleSleepAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Sleeping, a => Reset(a, device.State));
    return images.ResetAsync(ct);
  }

  /// <summary>
  /// Handles <c>reboot</c> event. Sets device status to "rebooting" and resets attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleRebootAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Rebooting, a => Reset(a, device.State));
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
  /// Clears EmulationStation session attributes (game, selection, platform, screensaver).
  /// History (last game start/end, achievements, settings changes, last screensaver game),
  /// connected controllers and host details are kept. Sets last game end if current state
  /// is <see cref="DeviceState.Playing"/>.
  /// </summary>
  /// <param name="current">Current attributes.</param>
  /// <param name="state">Current device state.</param>
  /// <returns>Attributes with session values cleared.</returns>
  internal static DeviceAttributes ResetSession(DeviceAttributes current, DeviceState state) =>
    current.WithGame(null) with
    {
      RomPath = null,
      RomFilename = null,
      CurrentGame = null,
      SelectedGame = null,
      SelectedCustomCollection = null,
      PlatformId = null,
      PlatformName = null,
      PlatformManufacturer = null,
      PlatformHardwareType = null,
      PlatformReleaseYear = null,
      PlatformGameCount = null,
      Screensaver = false,
      BackdropSource = null,
      PlatformLogoSource = null,
      LastGameEnd = state == DeviceState.Playing ? DateTime.UtcNow : current.LastGameEnd,
    };

  /// <summary>
  /// Clears session attributes and connected controllers, for shutdown/sleep/reboot.
  /// </summary>
  /// <param name="current">Current attributes.</param>
  /// <param name="state">Current device state.</param>
  /// <returns>Attributes with session values and controllers cleared.</returns>
  internal static DeviceAttributes Reset(DeviceAttributes current, DeviceState state) =>
    ResetSession(current, state) with
    {
      ConnectedControllers = ImmutableSortedDictionary<string, string>.Empty,
    };

  [LoggerMessage(Level = LogLevel.Information, Message = "Power command received: {Command}")]
  private partial void LogCommandReceived(BatoceraCommand command);
}
