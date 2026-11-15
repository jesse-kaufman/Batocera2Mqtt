using System.Text.Json;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Features.CurrentGame;

namespace Batocera2Mqtt.Tests.CurrentGame;

public sealed class PlatformNameTests
{
  [Fact]
  public void Uses_full_name_from_api()
  {
    var platform = new GameSystem { Id = "snes", Name = "Super Nintendo" };

    Assert.Equal("Super Nintendo", CurrentGameEventHandlers.GetPlatformName("snes", platform));
  }

  [Fact]
  public void Capitalizes_first_letter_of_collection_name()
  {
    var platform = new GameSystem
    {
      Id = "recent",
      Name = "last played",
      IsCollection = true,
    };

    Assert.Equal("Last played", CurrentGameEventHandlers.GetPlatformName("recent", platform));
  }

  [Fact]
  public void Keeps_non_collection_name_as_is()
  {
    var platform = new GameSystem { Id = "ports", Name = "ports" };

    Assert.Equal("ports", CurrentGameEventHandlers.GetPlatformName("ports", platform));
  }

  [Fact]
  public void Uses_id_when_lookup_failed()
  {
    Assert.Equal("ports", CurrentGameEventHandlers.GetPlatformName("ports", null));
  }

  [Theory]
  [InlineData("collections", "collections", "Collections")]
  [InlineData("favorites", "favorites", "Favorites")]
  [InlineData("recent", "last played", "Last played")]
  public void Capitalizes_collection_name_from_api_json(string id, string fullName, string expected)
  {
    // As sent by the API: string booleans and a duplicated "theme" key.
    var json = $$"""
      {
        "name": "{{id}}",
        "fullname": "{{fullName}}",
        "hardwareType": "auto collection",
        "manufacturer": "Collections",
        "theme": "auto-{{id}}",
        "theme": "auto-{{id}}",
        "visible": "true",
        "collection": "true",
        "gamesystem": "true",
        "groupsystem": "false",
        "totalGames": 2
      }
      """;

    var platform = JsonSerializer.Deserialize(
      json,
      EmulationStationApiJsonContext.Default.GameSystem
    );

    Assert.NotNull(platform);
    Assert.True(platform.IsCollection);
    Assert.Equal(expected, CurrentGameEventHandlers.GetPlatformName(id, platform));
  }

  [Theory]
  [InlineData("LEGO", true)]
  [InlineData("Darkwing Duck", true)]
  [InlineData("/userdata/roms/snes/Contra III (USA).zip", false)]
  public void Recognizes_custom_collection_entries(string romPath, bool expected)
  {
    Assert.Equal(expected, CurrentGameEventHandlers.IsCustomCollection(romPath));
  }
}
