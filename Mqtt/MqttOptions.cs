using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Mqtt;

/// <summary>
/// Options bound from the MQTT configuration section.
/// </summary>
public sealed class MqttOptions
{
  public const string SectionName = "Mqtt";

  [Required(AllowEmptyStrings = false)]
  public string Host { get; set; } = "";

  [Required]
  public int Port { get; set; }

  [Required(AllowEmptyStrings = false)]
  public string Username { get; set; } = "";

  [Required(AllowEmptyStrings = false)]
  public string? ClientId { get; set; } = "";

  [Required(AllowEmptyStrings = false)]
  public string? Password { get; set; }
  public string WillTopic { get; set; } = "";
}
