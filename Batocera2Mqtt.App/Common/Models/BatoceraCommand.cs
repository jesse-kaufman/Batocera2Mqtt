namespace Batocera2Mqtt.Common.Models;

/// <summary>
/// List of commands received from Home Assistant.
/// </summary>
public enum BatoceraCommand
{
  Shutdown,
  Reboot,
  Quit,
  Input,
}
