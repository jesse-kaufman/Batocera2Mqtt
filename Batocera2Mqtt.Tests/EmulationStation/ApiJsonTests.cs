using System.Text.Json;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.EmulationStation.Models;

namespace Batocera2Mqtt.Tests.EmulationStation;

public class ApiJsonTests
{
  private const string GameJson = """
    {
      "id": "b236f365c5618b637c83826109ef810f",
      "path": "/userdata/roms/ps4/CUSA00579/LEGO Batman 3 - Beyond Gotham.ps4",
      "name": "LEGO Batman 3 - Beyond Gotham",
      "systemName": "ps4",
      "desc": "LEGO Batman 3: Beyond Gotham is the sequel.",
      "thumbnail": "/systems/ps4/games/b236f365c5618b637c83826109ef810f/media/thumbnail",
      "genre": "Action, Adventure",
      "rating": "0.75",
      "releasedate": "20141111T000000",
      "developer": "TT Games",
      "publisher": "Warner Bros. Interactive Entertainment",
      "players": "1-2",
      "family": "LEGO",
      "favorite": "true",
      "hidden": "false",
      "kidgame": "false",
      "playcount": "1",
      "lastplayed": "20261018T154242",
      "gametime": "233",
      "lang": "en"
    }
    """;

  private const string GameSystemJson = """
    {
      "name": "prboom",
      "fullname": "PrBoom",
      "hardwareType": "port",
      "manufacturer": "Ports",
      "releaseYear": 1997,
      "theme": "prboom",
      "theme": "prboom",
      "extensions": [".iwad", ".pwad", ".wad"],
      "visible": "false",
      "group": "ports",
      "collection": "false",
      "gamesystem": "true",
      "groupsystem": "false",
      "totalGames": 3,
      "visibleGames": 2,
      "favoriteGames": 1,
      "playedGames": 1,
      "hiddenGames": 1,
      "mostPlayedGame": "Doom",
      "logo": "/systems/prboom/logo"
    }
    """;

  private static Game DeserializeGame(string json) =>
    JsonSerializer.Deserialize(json, EmulationStationApiJsonContext.Default.Game)!;

  [Fact]
  public void Game_deserializes_sample_payload()
  {
    var game = DeserializeGame(GameJson);

    Assert.Equal("b236f365c5618b637c83826109ef810f", game.Id);
    Assert.Equal("LEGO Batman 3 - Beyond Gotham", game.Name);
    Assert.Equal("ps4", game.GameSystemId);
    Assert.Equal("LEGO Batman 3: Beyond Gotham is the sequel.", game.Description);
    Assert.Equal("LEGO", game.Family);
    Assert.Equal("Action, Adventure", game.Genre);
    Assert.Equal("TT Games", game.Developer);
    Assert.Equal("Warner Bros. Interactive Entertainment", game.Publisher);
    Assert.Equal("1-2", game.Players);
    Assert.Equal(0.75, game.Rating);
    Assert.True(game.Favorite);
    Assert.False(game.IsHidden);
    Assert.False(game.IsKidGame);
    Assert.Equal(1, game.PlayCount);
    Assert.Equal(233, game.TotalPlayTime);
    Assert.Equal(new DateTime(2014, 11, 11), game.ReleaseDate);
    Assert.Equal(new DateTime(2026, 10, 18, 15, 42, 42), game.LastPlayed);
  }

  [Theory]
  [InlineData("not-a-date-time")]
  [InlineData("0")]
  [InlineData("")]
  public void Game_unset_dates_become_null(string value)
  {
    var json = GameJson
      .Replace("\"20141111T000000\"", $"\"{value}\"", StringComparison.Ordinal)
      .Replace("\"20261018T154242\"", $"\"{value}\"", StringComparison.Ordinal);

    var game = DeserializeGame(json);

    Assert.Null(game.ReleaseDate);
    Assert.Null(game.LastPlayed);
  }

  [Fact]
  public void Game_accepts_real_json_booleans()
  {
    var json = GameJson.Replace(
      "\"favorite\": \"true\"",
      "\"favorite\": true",
      StringComparison.Ordinal
    );

    Assert.True(DeserializeGame(json).Favorite);
  }

  [Fact]
  public void Game_invalid_boolean_throws()
  {
    var json = GameJson.Replace(
      "\"favorite\": \"true\"",
      "\"favorite\": \"yes\"",
      StringComparison.Ordinal
    );

    Assert.Throws<JsonException>(() => DeserializeGame(json));
  }

  [Fact]
  public void GameSystem_deserializes_sample_payload()
  {
    var system = JsonSerializer.Deserialize(
      GameSystemJson,
      EmulationStationApiJsonContext.Default.GameSystem
    )!;

    Assert.Equal("prboom", system.Id);
    Assert.Equal("PrBoom", system.Name);
    Assert.Equal("Ports", system.Manufacturer);
    Assert.Equal("port", system.HardwareType);
    Assert.Equal(1997, system.ReleaseYear);
    Assert.True(system.IsHidden); // "visible": "false" is flipped
    Assert.False(system.IsCollection);
    Assert.True(system.IsGameSystem);
    Assert.False(system.IsGroupedSystem);
    Assert.Equal("ports", system.ParentGroupId);
    Assert.Equal(3, system.TotalGameCount);
    Assert.Equal(2, system.VisibleGameCount);
    Assert.Equal(1, system.FavoriteGameCount);
    Assert.Equal(1, system.PlayedGameCount);
    Assert.Equal(1, system.HiddenGameCount);
    Assert.Equal("Doom", system.MostPlayedGame);
    Assert.NotNull(system.LogoUrl);
    Assert.False(system.LogoUrl.IsAbsoluteUri);
    Assert.Equal("/systems/prboom/logo", system.LogoUrl.ToString());
  }

  [Theory]
  [InlineData(
    "/userdata/roms/ps4/CUSA00579/LEGO Batman 3 - Beyond Gotham.ps4",
    "b236f365c5618b637c83826109ef810f"
  )]
  [InlineData(
    "/userdata/roms/ps3/Marvel - Ultimate Alliance (BLUS30010) [v1.00].squashfs",
    "526eddd23b66b0d9e6a8a218a9735b10"
  )]
  [InlineData(
    "/userdata/roms/ps3/LEGO Harry Potter - Years 5-7 (BLUS30794) [v1.01].squashfs",
    "ca36a0c5269773d5af3b2657fe898d09"
  )]
  public void GameId_matches_api_ids(string path, string expected) =>
    Assert.Equal(expected, GameId.FromPath(path));
}
