namespace Batocera2Mqtt.Daemon.Models;

/// <summary>
/// Static host details sent as the <c>host</c> attribute on the main sensor.
/// </summary>
public sealed record HostAttributes
{
  /// <summary>
  /// Batocera version (e.g. <c>41</c>), or null if unknown.
  /// </summary>
  public string? Version { get; init; }

  /// <summary>
  /// When the host booted, or null if unknown. Lets consumers show uptime
  /// without it being republished.
  /// </summary>
  public DateTime? BootTime { get; init; }

  /// <summary>
  /// Details from <c>batocera-info</c>, keyed by snake_case label (e.g. <c>cpu_model</c>).
  /// </summary>
  public IReadOnlyDictionary<string, string> Info { get; init; } = new Dictionary<string, string>();
}
