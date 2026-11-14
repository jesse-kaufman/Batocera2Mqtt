using System.Text.Json.Serialization;
using Batocera2Mqtt.Daemon.EmulationStation.Converters;

namespace Batocera2Mqtt.Daemon.EmulationStation.Models;

public sealed record GameSystem
{
  [JsonPropertyName("name")]
  public required string Id { get; init; }

  [JsonPropertyName("fullname")]
  public string Name { get; init; } = "";
  public string Manufacturer { get; init; } = "";

  /// <summary>
  /// Hardware type, e.g. <c>"console"</c>, <c>"port"</c>, <c>"auto collection"</c>.
  /// </summary>
  public string HardwareType { get; init; } = "";
  public int? ReleaseYear { get; init; }

  [JsonPropertyName("visible")]
  [JsonConverter(typeof(FlipBooleanConverter))]
  public bool IsHidden { get; init; }

  /// <summary>
  /// True if system is a EmulationStation collection.
  /// </summary>
  [JsonPropertyName("collection")]
  public bool IsCollection { get; init; }

  /// <summary>
  /// System ID of parent group if system is part of a group.
  /// </summary>
  [JsonPropertyName("group")]
  public string? ParentGroupId { get; init; }

  /// <summary>
  /// True if system is a game console or collection. False for "Ports".
  /// </summary>
  [JsonPropertyName("gamesystem")]
  public bool IsGameSystem { get; init; }

  /// <summary>
  /// True if system is a grouped system, such as "Ports".
  /// <para>
  /// Systems which are part of the group have their group property set to this
  /// system's
  /// </para>
  /// </summary>
  [JsonPropertyName("groupsystem")]
  public bool IsGroupedSystem { get; init; }

  [JsonPropertyName("totalgames")]
  public int TotalGameCount { get; init; }

  [JsonPropertyName("visiblegames")]
  public int VisibleGameCount { get; init; }

  [JsonPropertyName("favoritegames")]
  public int FavoriteGameCount { get; init; }

  [JsonPropertyName("playedgames")]
  public int PlayedGameCount { get; init; }

  [JsonPropertyName("hiddengames")]
  public int HiddenGameCount { get; init; }

  public string MostPlayedGame { get; init; } = "";

  [JsonPropertyName("logo")]
  [JsonConverter(typeof(StringToUriConverter))]
  public Uri? LogoUrl { get; init; }
}


/*
SAMPLE PAYLOADS:
{
  "name": "ps4",
  "fullname": "PlayStation 4",
  "hardwareType": "console",
  "manufacturer": "Sony",
  "releaseYear": 2013,
  "theme": "ps4",
  "theme": "ps4",
  "extensions": [".ps4"],
  "visible": "true",
  "collection": "false",
  "gamesystem": "true",
  "groupsystem": "false",
  "totalGames": 15,
  "visibleGames": 15,
  "favoriteGames": 0,
  "playedGames": 15,
  "hiddenGames": 0,
  "mostPlayedGame": "South Park - The Fractured but Whole",
  "logo": "/systems/ps4/logo"
}

{
  "name": "recent",
  "fullname": "last played",
  "hardwareType": "auto collection",
  "manufacturer": "Collections",
  "theme": "auto-lastplayed",
  "theme": "auto-lastplayed",
  "visible": "true",
  "collection": "true",
  "gamesystem": "true",
  "groupsystem": "false",
  "totalGames": 50,
  "visibleGames": 50,
  "favoriteGames": 5,
  "playedGames": 50,
  "hiddenGames": 0,
  "mostPlayedGame": "The Legend of Zelda : Ocarina of Time Master Quest",
  "logo": "/systems/recent/logo"
}

{
  "name": "prboom",
  "fullname": "PrBoom",
  "hardwareType": "port",
  "manufacturer": "Ports",
  "theme": "prboom",
  "theme": "prboom",
  "extensions": [".iwad", ".pwad", ".wad"],
  "visible": "false",
  "group": "ports",
  "collection": "false",
  "gamesystem": "true",
  "groupsystem": "false",
  "totalGames": 1,
  "visibleGames": 1,
  "favoriteGames": 0,
  "playedGames": 1,
  "hiddenGames": 0,
  "mostPlayedGame": "Doom",
  "logo": "/systems/prboom/logo"
},
*/
