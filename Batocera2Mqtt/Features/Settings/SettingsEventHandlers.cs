using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.Settings;

/// <summary>
/// Handles <c>settings-changed</c> and <c>controls-changed</c> events.
/// - Registers "Last settings change" and "Last control mapping change" sensors.
/// - Updates "Last settings change" and "Last control mapping change" attributes on device".
/// </summary>
/// <param name="device">Device instance to update.</param>
public sealed class SettingsEventHandlers(Device device)
{
  /// <summary>
  /// Handles <c>settings-changed</c> event from Batocera.
  /// Updates "Last setting change" attribute on device.
  /// </summary>
  public Task HandleSettingsChangedAsync()
  {
    device.Update(null, a => a with { LastSettingsChange = DateTime.UtcNow });
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>controls-changed</c> event from Batocera.
  /// Updates "Last control mapping change" attribute on device.
  /// </summary>
  public Task HandleControlsChangedAsync()
  {
    device.Update(null, a => a with { LastControlMappingChange = DateTime.UtcNow });
    return Task.CompletedTask;
  }
}
