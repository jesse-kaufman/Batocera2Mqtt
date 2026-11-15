using System.Collections.Immutable;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Features.Power;

namespace Batocera2Mqtt.Tests.Power;

public sealed class PowerResetTests
{
  private static readonly DateTime Start = new(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
  private static readonly DateTime PreviousEnd = new(2026, 11, 14, 22, 0, 0, DateTimeKind.Utc);

  private static readonly DeviceAttributes Playing = new()
  {
    RomPath = "/userdata/roms/snes/game.zip",
    RomFilename = "game.zip",
    CurrentGame = "Game",
    SelectedGame = "Game",
    PlatformId = "snes",
    PlatformName = "Super Nintendo",
    GameGenre = "Platform",
    ConnectedControllers = ImmutableSortedDictionary<string, string>.Empty.Add(
      "/dev/input/js0",
      "Pad"
    ),
    Screensaver = true,
    ScreensaverGame = "Other game",
    ScreensaverPlatform = "Mega Drive",
    LastGameStart = Start,
    LastGameEnd = PreviousEnd,
    LastAchievement = "First steps",
    LastAchievementAt = Start,
    LastSettingsChange = Start,
    LastControlMappingChange = Start,
    Host = new HostAttributes { Version = "41" },
  };

  [Fact]
  public void Reset_clears_session_attributes()
  {
    var reset = PowerEventHandlers.Reset(Playing, DeviceState.Idle);

    Assert.Null(reset.RomPath);
    Assert.Null(reset.RomFilename);
    Assert.Null(reset.CurrentGame);
    Assert.Null(reset.SelectedGame);
    Assert.Null(reset.PlatformId);
    Assert.Null(reset.PlatformName);
    Assert.Null(reset.GameGenre);
    Assert.Empty(reset.ConnectedControllers);
    Assert.False(reset.Screensaver);
  }

  [Fact]
  public void Reset_keeps_history_and_host()
  {
    var reset = PowerEventHandlers.Reset(Playing, DeviceState.Idle);

    Assert.Equal(Start, reset.LastGameStart);
    Assert.Equal(PreviousEnd, reset.LastGameEnd);
    Assert.Equal("First steps", reset.LastAchievement);
    Assert.Equal(Start, reset.LastAchievementAt);
    Assert.Equal(Start, reset.LastSettingsChange);
    Assert.Equal(Start, reset.LastControlMappingChange);
    Assert.Equal("Other game", reset.ScreensaverGame);
    Assert.Equal("Mega Drive", reset.ScreensaverPlatform);
    Assert.Same(Playing.Host, reset.Host);
  }

  [Fact]
  public void Reset_while_playing_sets_last_game_end()
  {
    var before = DateTime.UtcNow;
    var reset = PowerEventHandlers.Reset(Playing, DeviceState.Playing);

    Assert.NotNull(reset.LastGameEnd);
    Assert.InRange(reset.LastGameEnd.Value, before, DateTime.UtcNow);
    Assert.Equal(Start, reset.LastGameStart);
  }
}
