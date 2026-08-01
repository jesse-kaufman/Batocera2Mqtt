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

  /// <summary>
  /// Path to the named pipe (FIFO) that Batocera event scripts write to.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string EventPipe { get; set; } = "/var/run/batocera2mqtt.fifo";
}
