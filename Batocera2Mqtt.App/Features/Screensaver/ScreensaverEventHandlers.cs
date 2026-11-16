using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.Screensaver;

/// <summary>
/// Event handlers for screensaver-related events.
/// </summary>
/// <param name="device">Current device state.</param>
/// <param name="images">Publisher for the game backdrop, put back when the screensaver stops.</param>
public sealed class ScreensaverEventHandlers(Device device, ImagePublisher images)
{
  /// <summary>
  /// Handles <c>screensaver-start</c> event. Sets device status to "screensaver"
  /// and sets <c>screensaver_running</c> attribute.
  /// </summary>
  public Task HandleScreensaverStartAsync()
  {
    device.Update(DeviceState.Screensaver, a => a with { Screensaver = true });
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>screensaver-stop</c> event. Sets device state to "idle", updates
  /// device attribute, and puts the selected game's backdrop back in place of the
  /// screensaver game's.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleScreensaverStopAsync(CancellationToken ct)
  {
    device.Update(DeviceState.Idle, a => a with { Screensaver = false });
    return images.RestoreGameBackdropAsync(ct);
  }
}
