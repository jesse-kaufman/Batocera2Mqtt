using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Discovery;

/// <summary>
/// Options bound from the Discovery configuration section.
/// </summary>
public sealed class DiscoveryOptions
{
  public const string SectionName = "Discovery";

  [Required(AllowEmptyStrings = false)]
  public string Prefix { get; set; } = "homeassistant";

  [Required(AllowEmptyStrings = false)]
  public string DeviceId { get; set; } = "";

  [Required(AllowEmptyStrings = false)]
  public string DeviceName { get; set; } = "Batocera";

  /// <summary>
  /// Port the Batocera web API/UI listens on. Used to call the EmulationStation
  /// API and to build the device's configuration URL shown in Home Assistant.
  /// </summary>
  [Range(1, 65535)]
  public int WebApiPort { get; set; } = 1234;
}
