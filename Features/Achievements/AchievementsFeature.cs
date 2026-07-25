using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Common.Models.Discovery;

namespace Batocera2Mqtt.Features.Achievements;

public sealed class AchievementsFeature(Device device) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.Achievements };

  /// <inheritdoc/>
  public IReadOnlyList<SensorDefinition> Sensors { get; } =
  [
    new SensorDefinition(
      "achievement",
      new SensorDiscovery
      {
        Name = "Last Achievement",
        Icon = "mdi:controller",
        ValueTemplate = "{{ value_json.attributes.last_achievement | default('none') }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] data, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.Achievements => HandleAchievementsAsync(data, ct),
      _ => Task.CompletedTask,
    };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>achievements</c> event. Sets <c>last_achievement</c> and
  /// <c>last_achievement_at</c> attribute.
  /// </summary>
  /// <param name="data">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleAchievementsAsync(string[] data, CancellationToken ct) =>
    device.UpdateAsync(
      null,
      a =>
        a with
        {
          LastAchievement = string.Join(", ", data),
          LastAchievementAt = DateTime.UtcNow,
        },
      ct
    );
}
