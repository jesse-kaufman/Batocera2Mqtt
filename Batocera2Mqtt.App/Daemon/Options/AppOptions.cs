using System.ComponentModel.DataAnnotations;

namespace Batocera2Mqtt.Daemon.Options;

/// <summary>
/// Options bound from the MQTT configuration section.
/// </summary>
public sealed class AppOptions
{
  public const string SectionName = "App";

  /// <summary>
  /// Path to the named pipe (FIFO) that Batocera event scripts write to.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string EventPipe { get; set; } = "/var/run/batocera2mqtt.fifo";

  /// <summary>
  /// Image published when no game is running, or when a game has no cover art.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string DefaultImage { get; set; } = "/usr/share/batocera/splash/boot-logo.png";

  /// <summary>
  /// Directory holding per-system logos, named after the Batocera system id.
  /// Change this to use a different EmulationStation theme's artwork.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string SystemLogoDirectory { get; set; } =
    "/usr/share/emulationstation/themes/es-theme-carbon/art/logos";

  /// <summary>
  /// Directory holding PNGs converted from the theme's SVG logos. Safe to delete;
  /// it is rebuilt on demand.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string LogoCacheDirectory { get; set; } = "/userdata/system/batocera2mqtt/cache/logos";

  /// <summary>
  /// Directory holding resized game covers, named by the source image's hash.
  /// Safe to delete; it is rebuilt on demand.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string CoverCacheDirectory { get; set; } = "/userdata/system/batocera2mqtt/cache/covers";
}
