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
  public string DefaultImage { get; set; } =
    "/usr/share/emulationstation/resources/services/logo-tri.png";

  /// <summary>
  /// Directory holding per-platform logos, named by platform ID.
  /// Change this to use a different EmulationStation theme's artwork.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string PlatformLogoDirectory { get; set; } =
    "/usr/share/emulationstation/themes/es-theme-carbon/art/logos";

  /// <summary>
  /// Directory holding PNGs converted from the theme's SVG logos. Safe to delete;
  /// it is rebuilt on demand.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string LogoCacheDirectory { get; set; } = "/userdata/system/batocera2mqtt/cache/logos";

  /// <summary>
  /// Media to use for the game backdrop, in order of preference: a comma-separated
  /// list of EmulationStation media types, e.g. <c>FanArt,Image,TitleShot</c>
  /// (<c>Image</c> is the screenshot). A single string rather than a list, so an
  /// override replaces the whole order instead of merging with it entry by entry.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string BackdropMediaTypes { get; set; } = "FanArt,Image,TitleShot";

  /// <summary>
  /// Directory holding resized game covers, named by the source image's hash.
  /// Safe to delete; it is rebuilt on demand.
  /// </summary>
  [Required(AllowEmptyStrings = false)]
  public string CoverCacheDirectory { get; set; } = "/userdata/system/batocera2mqtt/cache/covers";

  /// <summary>
  /// Seconds between screenshots of the running game; 0 turns screenshots off.
  /// </summary>
  [Range(0, 86400)]
  public int ScreenshotInterval { get; set; } = 30;
}
