namespace Batocera2Mqtt.Daemon.Commands;

/// <summary>
/// Shell commands run when Home Assistant sends a command, keyed by the command
/// name from <c>BatoceraCommand</c>. Override in appsettings.local.json to suit a
/// particular device, or set a command to an empty string to disable it.
/// </summary>
public sealed class CommandOptions
{
  public const string SectionName = "Commands";

  public string Shutdown { get; set; } = "";

  public string Reboot { get; set; } = "";

  public string Quit { get; set; } = "";
}
