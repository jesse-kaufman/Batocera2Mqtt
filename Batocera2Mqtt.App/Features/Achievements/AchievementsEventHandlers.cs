using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.Achievements;

/// <summary>
/// Handles achievement-related events.
/// </summary>
/// <param name="device">Current device state.</param>
public sealed class AchievementsEventHandlers(Device device)
{
  /// <summary>
  /// Handles <c>achievements</c> event. Sets <c>last_achievement</c> and
  /// <c>last_achievement_at</c> attribute.
  /// </summary>
  /// <param name="data">Event data.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  public Task HandleAchievementsAsync(string[] data, CancellationToken stoppingToken)
  {
    var _ = stoppingToken;
    device.Update(null, a =>
      a with
      {
        LastAchievement = string.Join(", ", data),
        LastAchievementAt = DateTime.UtcNow,
      }
    );

    return Task.CompletedTask;
  }
}
