namespace Batocera2Mqtt.Daemon.Models;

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
