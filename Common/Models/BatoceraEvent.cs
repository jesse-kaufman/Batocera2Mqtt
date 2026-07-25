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

  // Settings
  ControlsChanged,
  SettingsChanged,

  // System state
  Quit,
  Reboot,
  Resume,
  Shutdown,
  Sleep,
  Suspend,
  Wake,

  // Screensaver
  ScreensaverStart,
  ScreensaverStop,

  // Achievements
  Achievements,
}
