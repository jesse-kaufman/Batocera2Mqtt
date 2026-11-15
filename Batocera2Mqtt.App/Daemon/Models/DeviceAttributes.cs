using System.Collections.Immutable;

namespace Batocera2Mqtt.Daemon.Models;

/// <summary>
/// Model of data sent as MQTT attributes.
/// </summary>
public sealed record DeviceAttributes
{
  public string? RomPath { get; init; }
  public string? RomFilename { get; init; }
  public string? CurrentGame { get; init; }
  public string? SelectedGame { get; init; }
  public string? SystemId { get; init; }
  public string? SystemName { get; init; }
  public string? SystemManufacturer { get; init; }
  public string? SystemHardwareType { get; init; }
  public int? SystemReleaseYear { get; init; }

  // Details of the selected game (also the running game while playing).
  public string? GameDescription { get; init; }
  public string? GameGenre { get; init; }
  public string? GameDeveloper { get; init; }
  public string? GamePublisher { get; init; }
  public string? GameFamily { get; init; }
  public string? GamePlayers { get; init; }
  public DateOnly? GameReleaseDate { get; init; }

  /// <summary>
  /// Rating from 0 to 1, or null when unrated.
  /// </summary>
  public double? GameRating { get; init; }
  public bool? GameFavorite { get; init; }
  public int? GamePlayCount { get; init; }
  public DateTime? GameLastPlayed { get; init; }

  /// <summary>
  /// Total time played, in seconds.
  /// </summary>
  public int? GamePlayTime { get; init; }
  public bool Screensaver { get; init; }

  // Game shown by the screensaver; kept after it stops.
  public string? ScreensaverGame { get; init; }
  public string? ScreensaverSystem { get; init; }
  public DateTime? LastGameStart { get; init; }
  public DateTime? LastGameEnd { get; init; }
  public ImmutableSortedDictionary<string, string> ConnectedControllers { get; init; } =
    ImmutableSortedDictionary<string, string>.Empty;
  public int ControllerCount => ConnectedControllers.Count;
  public string? LastAchievement { get; init; }
  public DateTime? LastAchievementAt { get; init; }
  public DateTime? LastSettingsChange { get; init; }
  public DateTime? LastControlMappingChange { get; init; }
}
