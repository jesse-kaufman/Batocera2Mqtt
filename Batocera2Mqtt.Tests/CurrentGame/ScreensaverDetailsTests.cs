using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Features.CurrentGame;

namespace Batocera2Mqtt.Tests.CurrentGame;

public sealed class ScreensaverDetailsTests
{
  [Fact]
  public void Is_null_when_neither_lookup_succeeded() =>
    Assert.Null(CurrentGameEventHandlers.GetScreensaverDetails(null, null));

  [Fact]
  public void Copies_game_and_platform_details()
  {
    var game = new Game
    {
      Id = "abc",
      Path = "/userdata/roms/megadrive/dd3.md",
      Name = "Double Dragon 3",
      GameSystemId = "megadrive",
      Genre = "Beat 'em up",
      Developer = "",
      Rating = 0.6,
      PlayCount = 2,
      TotalPlayTime = 600,
      ReleaseDate = new DateTime(1992, 1, 1),
    };
    var platform = new GameSystem
    {
      Id = "megadrive",
      Manufacturer = "Sega",
      HardwareType = "console",
      ReleaseYear = 1988,
    };

    var details = CurrentGameEventHandlers.GetScreensaverDetails(game, platform);

    Assert.NotNull(details);
    Assert.Equal("Beat 'em up", details.Genre);
    Assert.Null(details.Developer);
    Assert.Equal(0.6, details.Rating);
    Assert.Equal(2, details.PlayCount);
    Assert.Equal(600, details.PlayTime);
    Assert.Equal(new DateOnly(1992, 1, 1), details.ReleaseDate);
    Assert.Equal("Sega", details.PlatformManufacturer);
    Assert.Equal("console", details.PlatformHardwareType);
    Assert.Equal(1988, details.PlatformReleaseYear);
  }

  [Fact]
  public void Leaves_unrated_game_without_rating()
  {
    var game = new Game
    {
      Id = "abc",
      Path = "/userdata/roms/megadrive/dd3.md",
      Name = "Double Dragon 3",
      GameSystemId = "megadrive",
    };

    Assert.Null(CurrentGameEventHandlers.GetScreensaverDetails(game, null)?.Rating);
  }
}
