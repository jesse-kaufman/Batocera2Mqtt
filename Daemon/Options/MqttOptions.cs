using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Options;

/// <summary>
/// Options bound from the MQTT configuration section.
/// </summary>
public sealed class MqttOptions
{
  public const string SectionName = "Mqtt";

  [Required(AllowEmptyStrings = false)]
  public string Host { get; set; } = "localhost";

  [Required]
  public int Port { get; set; } = 1883;

  [Required(AllowEmptyStrings = false)]
  public string Username { get; set; } = "batocera-mqtt";

  [Required(AllowEmptyStrings = false)]
  public string? ClientId { get; set; } = "batocera2mqtt";

  [Required(AllowEmptyStrings = false)]
  public string? Password { get; set; }
}
