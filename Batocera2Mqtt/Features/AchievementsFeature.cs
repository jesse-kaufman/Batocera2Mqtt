using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features;

/// <summary>
/// Handles achievement-related events.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="device">Current device state.</param>
public sealed class AchievementsFeature(DeviceConfig deviceIdentity, Device device) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.Achievements };

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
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
      BatoceraEvent.Achievements => HandleAchievementsAsync(data, stoppingToken),
      _ => Task.CompletedTask,
    };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>achievements</c> event. Sets <c>last_achievement</c> and
  /// <c>last_achievement_at</c> attribute.
  /// </summary>
  /// <param name="data">Event data.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  private Task HandleAchievementsAsync(string[] data, CancellationToken stoppingToken)
  {
    var _ = stoppingToken;
    device.Update(
      null,
      a => a with { LastAchievement = string.Join(", ", data), LastAchievementAt = DateTime.UtcNow }
    );

    return Task.CompletedTask;
  }
}
