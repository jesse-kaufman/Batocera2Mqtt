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

  /// <summary>
  /// Custom collection under the cursor while browsing the <c>collections</c> group,
  /// or null when not browsing it.
  /// </summary>
  public string? SelectedCustomCollection { get; init; }
  public string? PlatformId { get; init; }
  public string? PlatformName { get; init; }
  public string? PlatformManufacturer { get; init; }
  public string? PlatformHardwareType { get; init; }
  public int? PlatformReleaseYear { get; init; }

  /// <summary>
  /// Number of games shown in the platform's game list (hidden games left out).
  /// </summary>
  public int? PlatformGameCount { get; init; }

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
  public string? ScreensaverPlatform { get; init; }

  /// <summary>
  /// Details of the game shown by the screensaver; kept after it stops, like
  /// <see cref="ScreensaverGame"/>. Null when its lookup failed.
  /// </summary>
  public ScreensaverDetails? ScreensaverDetails { get; init; }

  /// <summary>
  /// Media the game backdrop was taken from (<c>fanart</c>, <c>screenshot</c>,
  /// <c>titleshot</c>, etc.), or null while it holds the default image.
  /// </summary>
  public string? BackdropSource { get; init; }

  /// <summary>
  /// Platform the selected platform logo is for, or null while it holds the
  /// default image (the theme has no logo for the platform).
  /// </summary>
  public string? PlatformLogoSource { get; init; }

  public DateTime? LastGameStart { get; init; }
  public DateTime? LastGameEnd { get; init; }
  public ImmutableSortedDictionary<string, string> ConnectedControllers { get; init; } =
    ImmutableSortedDictionary<string, string>.Empty;
  public int ControllerCount => ConnectedControllers.Count;
  public string? LastAchievement { get; init; }
  public DateTime? LastAchievementAt { get; init; }
  public DateTime? LastSettingsChange { get; init; }
  public DateTime? LastControlMappingChange { get; init; }

  /// <summary>
  /// Static host details; kept when other attributes are reset.
  /// </summary>
  public HostAttributes? Host { get; init; }
}
