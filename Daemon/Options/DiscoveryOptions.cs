using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Options;

/// <summary>
/// Options bound from the Discovery configuration section.
/// </summary>
public sealed class DiscoveryOptions
{
  public const string SectionName = "Discovery";

  [Required(AllowEmptyStrings = false)]
  public string Prefix { get; set; } = "";

  [Required(AllowEmptyStrings = false)]
  public string DeviceId { get; set; } = "";

  [Required(AllowEmptyStrings = false)]
  public string DeviceName { get; set; } = "";
}
