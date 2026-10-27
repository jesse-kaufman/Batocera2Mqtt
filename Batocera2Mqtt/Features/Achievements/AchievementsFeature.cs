using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.Achievements;

/// <summary>
/// Handles achievement-related events.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="eventHandlers">Event handlers for achievement events.</param>
public sealed class AchievementsFeature(
  DeviceConfig deviceIdentity,
  AchievementsEventHandlers eventHandlers
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.Achievements };

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    //
    // Last achievement (sensor)
    //
    Entity.Create(
      "achievement",
      new DiscoverySensor
      {
        Name = "Last Achievement",
        Icon = "mdi:trophy",
        StateTopic = deviceIdentity.StateTopic,
        DeviceClass = "timestamp",
        ValueTemplate = "{{ value_json.attributes.last_achievement | as_datetime('never') }}",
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
      BatoceraEvent.Achievements => eventHandlers.HandleAchievementsAsync(data, stoppingToken),
      _ => Task.CompletedTask,
    };
}
