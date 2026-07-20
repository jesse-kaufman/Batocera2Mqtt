using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Options;

/// <summary>
/// Options bound from the MQTT configuration section.
/// </summary>
public sealed class MqttOptions
{
  public const string SectionName = "Mqtt";

  [Required(AllowEmptyStrings = false)]
  public string Host { get; init; } = "localhost";

  [Required]
  public int Port { get; init; } = 1883;

  [Required(AllowEmptyStrings = false)]
  public string Username { get; init; } = "batocera-mqtt";

  [Required(AllowEmptyStrings = false)]
  public string ClientId { get; init; } = "batocera2mqtt";

  [Required(AllowEmptyStrings = false)]
  public required string Password { get; init; }
}
