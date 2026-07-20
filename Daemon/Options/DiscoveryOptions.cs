using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Options;

public sealed class DiscoveryOptions
{
  public const string SectionName = "Mqtt";

  [Required(AllowEmptyStrings = false)]
  public string Prefix { get; set; } = "homeassistant";

  [Required(AllowEmptyStrings = false)]
  public string DeviceId { get; set; } = "batocera";

  [Required(AllowEmptyStrings = false)]
  public string DeviceName { get; set; } = "Batocera";
}
