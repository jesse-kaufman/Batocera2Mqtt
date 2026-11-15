using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Features.Settings;

/// <inheritdoc />
public sealed partial class SettingsFeature
{
  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "settings_changed",
      new DiscoverySensor
      {
        Name = "Last Settings Change",
        EntityCategory = "diagnostic",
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
        EntityCategory = "diagnostic",
        Icon = "mdi:cog",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.last_control_mapping_change | default('none') }}",
      }
    ),
  ];
}
