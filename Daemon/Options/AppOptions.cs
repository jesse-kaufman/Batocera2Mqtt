using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Options;

public sealed class AppOptions
{
  public const string SectionName = "App";

  [Required(AllowEmptyStrings = false)]
  public string GameSystemsFile { get; set; } = "Data/game-systems.json";
}
