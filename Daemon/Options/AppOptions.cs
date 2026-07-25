using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Options;

/// <summary>
/// Options bound from the MQTT configuration section.
/// </summary>
public sealed class AppOptions
{
  public const string SectionName = "App";

  [Required(AllowEmptyStrings = false)]
  public string GameSystemsFile { get; set; } = "";
}
