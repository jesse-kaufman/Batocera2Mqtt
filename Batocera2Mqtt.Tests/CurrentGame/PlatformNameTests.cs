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
}
