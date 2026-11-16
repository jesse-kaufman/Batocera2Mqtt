namespace Batocera2Mqtt.Daemon.Models;

/// <summary>
/// Details of the game shown by the screensaver and its platform, sent as the
/// <c>screensaver_details</c> attribute; the same fields as the selected game's
/// <c>game_*</c> and <c>platform_*</c> attributes. Null fields are unknown.
/// </summary>
public sealed record ScreensaverDetails
{
  public string? Description { get; init; }
  public string? Genre { get; init; }
  public string? Developer { get; init; }
  public string? Publisher { get; init; }
  public string? Family { get; init; }
  public string? Players { get; init; }
  public DateOnly? ReleaseDate { get; init; }

  /// <summary>
  /// Rating from 0 to 1, or null when unrated.
  /// </summary>
  public double? Rating { get; init; }
  public bool? Favorite { get; init; }
  public int? PlayCount { get; init; }
  public DateTime? LastPlayed { get; init; }

  /// <summary>
  /// Total time played, in seconds.
  /// </summary>
  public int? PlayTime { get; init; }
  public string? PlatformManufacturer { get; init; }
  public string? PlatformHardwareType { get; init; }
  public int? PlatformReleaseYear { get; init; }
}
