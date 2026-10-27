using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features;

/// <summary>
/// Handles <c>settings-changed</c> and <c>controls-changed</c> events.
/// - Registers "Last settings change" and "Last control mapping change" sensors.
/// - Updates "Last settings change" and "Last control mapping change" attributes on device".
/// </summary>
/// <param name="deviceIdentity">Device identity for access to state topic.</param>
/// <param name="device">Device instance to update.</param>
public sealed class SettingsFeature(DeviceConfig deviceIdentity, Device device) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.SettingsChanged, BatoceraEvent.ControlsChanged };

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "settings_changed",
      new DiscoverySensor
      {
        Name = "Last Settings Change",
        Icon = "mdi:cog",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.last_settings_change | default('none') }}",
      }
    ),
    Entity.Create(
      "controls_changed",
      new DiscoverySensor
      {
        Name = "Last Control Mapping Change",
        Icon = "mdi:cog",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.last_control_mapping_change | default('none') }}",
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
      BatoceraEvent.SettingsChanged => HandleSettingsChangedAsync(),
      BatoceraEvent.ControlsChanged => HandleControlsChangedAsync(),
      _ => Task.CompletedTask,
    };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>settings-changed</c> event from Batocera.
  /// Updates "Last setting change" attribute on device.
  /// </summary>
  private Task HandleSettingsChangedAsync()
  {
    device.Update(null, a => a with { LastSettingsChange = DateTime.UtcNow });
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>controls-changed</c> event from Batocera.
  /// Updates "Last control mapping change" attribute on device.
  /// </summary>
  private Task HandleControlsChangedAsync()
  {
    device.Update(null, a => a with { LastControlMappingChange = DateTime.UtcNow });
    return Task.CompletedTask;
  }
}
