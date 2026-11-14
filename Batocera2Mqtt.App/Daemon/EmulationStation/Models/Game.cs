using System.Text.Json.Serialization;
using Batocera2Mqtt.Daemon.EmulationStation.Converters;

namespace Batocera2Mqtt.Daemon.EmulationStation.Models;

/*
SAMPLE PAYLOAD:
  {
    "id": "cf39d3ee5fc15944a063d2d94603bbb4",
    "path": "/userdata/roms/ps4/CUSA06262/LEGO Worlds.ps4",
    "name": "LEGO Worlds",
    "systemName": "ps4",
    "thumbnail": "/systems/ps4/games/cf39d3ee5fc15944a063d2d94603bbb4/media/thumbnail",
    "rating": "0.000000",
    "releasedate": "not-a-date-time",
    "family": "LEGO",
    "favorite": "false",
    "hidden": "false",
    "kidgame": "false",
    "playcount": "1",
    "lastplayed": "20261018T150530",
    "gametime": "2561",
    "lang": "en",
    "scraperId": "397272"
  }
*/

/// <summary>
/// Represents game data from API.
/// </summary>
public sealed record Game
{
  public required string Id { get; init; }
  public required string Path { get; init; }
  public required string Name { get; init; }

  [JsonPropertyName("systemname")]
  public required string GameSystemId { get; init; }

  [JsonPropertyName("desc")]
  public string Description { get; init; } = "";
  public string Thumbnail { get; init; } = "";
  public string Genre { get; init; } = "";
  public string Developer { get; init; } = "";
  public string Publisher { get; init; } = "";

  /// <summary>
  /// Rating from 0 to 1, where 0 means unrated.
  /// </summary>
  public double Rating { get; init; }

  /// <summary>
  /// Number of players, e.g. <c>"2"</c> or <c>"1-4"</c>.
  /// </summary>
  public string Players { get; init; } = "";

  [JsonConverter(typeof(ApiDateConverter))]
  public DateTime? ReleaseDate { get; init; }
  public string Family { get; init; } = "";
  public bool Favorite { get; init; }

  [JsonPropertyName("hidden")]
  public bool IsHidden { get; init; }

  [JsonPropertyName("kidgame")]
  public bool IsKidGame { get; init; }
  public int PlayCount { get; init; }

  [JsonConverter(typeof(ApiDateConverter))]
  public DateTime? LastPlayed { get; init; }

  /// <summary>
  /// Total time played, in seconds.
  /// </summary>
  [JsonPropertyName("gametime")]
  public int TotalPlayTime { get; init; }

  [JsonPropertyName("lang")]
  public string Language { get; init; } = "";
}
