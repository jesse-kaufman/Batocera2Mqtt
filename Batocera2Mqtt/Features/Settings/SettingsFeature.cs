using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.Settings;

/// <summary>
/// Handles <c>settings-changed</c> and <c>controls-changed</c> events.
/// - Registers "Last settings change" and "Last control mapping change" sensors.
/// - Updates "Last settings change" and "Last control mapping change" attributes on device".
/// </summary>
/// <param name="deviceIdentity">Device identity for access to state topic.</param>
/// <param name="eventHandlers">Event handlers for settings.</param>
public sealed partial class SettingsFeature(
  DeviceConfig deviceIdentity,
  SettingsEventHandlers eventHandlers
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.SettingsChanged, BatoceraEvent.ControlsChanged };

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) =>
    type switch
    {
      BatoceraEvent.SettingsChanged => eventHandlers.HandleSettingsChangedAsync(),
      BatoceraEvent.ControlsChanged => eventHandlers.HandleControlsChangedAsync(),
      _ => Task.CompletedTask,
    };
}
