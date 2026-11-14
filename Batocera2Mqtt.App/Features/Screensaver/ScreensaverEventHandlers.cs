using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.Screensaver;

/// <summary>
/// Event handlers for screensaver-related events.
/// </summary>
/// <param name="device">Current device state.</param>
public sealed class ScreensaverEventHandlers(Device device)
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
  /// Handles <c>screensaver-stop</c> event. Sets device state to "idle" and updates device attribute.
  /// </summary>
  public Task HandleScreensaverStopAsync()
  {
    device.Update(DeviceState.Idle, a => a with { Screensaver = false });
    return Task.CompletedTask;
  }
}
