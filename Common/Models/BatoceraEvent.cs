namespace Batocera2Mqtt.Common.Models;

public enum BatoceraEvent
{
  // Current game/system
  SystemSelected,
  GameSelected,
  GameStart,
  GameEnd,

  // Controllers
  ControllerConnected,
  ControllerDisconnected,

  // System state
  Sleep,
  Wake,
  Shutdown,
  Reboot,
  Quit,

  // Screensaver
  ScreensaverStart,
  ScreensaverStop,

  // Achievements
  Achievements,
}
