using System.Diagnostics;
using System.Text.RegularExpressions;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Daemon.Host;

/// <summary>
/// Static host details: <c>batocera-info</c> output (model, CPU, kernel, display,
/// etc.), the OS name and version, and boot time, each read once on first use.
/// </summary>
/// <param name="logger">Logger instance.</param>
public sealed partial class HostInfo(ILogger<HostInfo> logger)
{
  /// <summary>
  /// <c>batocera-info</c> fields that change at runtime. They are read directly
  /// by the stats reader instead, so they're left out to avoid stale values.
  /// </summary>
  private static readonly HashSet<string> DynamicKeys =
  [
    "temperature",
    "available_memory",
    "data_partition_available_space",
  ];

  private readonly Lazy<IReadOnlyDictionary<string, string>> _values = new(() => Load(logger));

  private readonly Lazy<(string? Name, string? Version)> _os = new(() =>
    ReadLines("/etc/os-release", ParseOsRelease, (null, null))
  );

  private readonly Lazy<DateTime?> _bootTime = new(() =>
    ReadLines("/proc/stat", ParseBootTime, null)
  );

  /// <summary>
  /// Host details keyed by snake_case label (e.g. <c>cpu_model</c>), without
  /// runtime values. Empty if <c>batocera-info</c> could not be run.
  /// </summary>
  public IReadOnlyDictionary<string, string> Values => _values.Value;

  /// <summary>
  /// Hardware model (e.g. <c>SER8</c>), or null if unknown.
  /// </summary>
  public string? Model => Values.GetValueOrDefault("model");

  /// <summary>
  /// OS name from <c>/etc/os-release</c> (e.g. <c>batocera.linux</c>), or null if unknown.
  /// </summary>
  public string? OsName => _os.Value.Name;

  /// <summary>
  /// Batocera version from <c>/etc/os-release</c> (e.g. <c>41</c>), or null if unknown.
  /// </summary>
  public string? OsVersion => _os.Value.Version;

  /// <summary>
  /// When the host booted (UTC), or null if unknown.
  /// </summary>
  public DateTime? BootTime => _bootTime.Value;

  /// <summary>
  /// Returns host details for the <c>host</c> attribute on the main sensor.
  /// </summary>
  /// <returns>Host attributes.</returns>
  public HostAttributes ToAttributes() =>
    new()
    {
      Version = OsVersion,
      BootTime = BootTime,
      Info = Values,
    };

  /// <summary>
  /// Parses OS name and version from the <c>PRETTY_NAME=</c> line of
  /// <c>/etc/os-release</c> (e.g. <c>PRETTY_NAME="batocera.linux 41"</c>).
  /// </summary>
  /// <param name="lines">File lines.</param>
  /// <returns>OS name and version; null for parts that are missing.</returns>
  public static (string? Name, string? Version) ParseOsRelease(IEnumerable<string> lines)
  {
    const string prefix = "PRETTY_NAME=";
    var line = lines.FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal));
    if (line is null)
      return (null, null);

    var parts = line[prefix.Length..].Trim('"', ' ').Split(' ', 2, StringSplitOptions.TrimEntries);
    return (parts[0].Length > 0 ? parts[0] : null, parts.Length > 1 ? parts[1] : null);
  }

  /// <summary>
  /// Parses boot time from the <c>btime</c> line of <c>/proc/stat</c> (seconds since the epoch).
  /// </summary>
  /// <param name="lines">File lines.</param>
  /// <returns>Boot time (UTC), or null if not found.</returns>
  public static DateTime? ParseBootTime(IEnumerable<string> lines)
  {
    const string prefix = "btime ";
    var line = lines.FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal));
    return long.TryParse(line?[prefix.Length..].Trim(), out var seconds)
      ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
      : null;
  }

  /// <summary>
  /// Parses <c>batocera-info</c> output. Each line is <c>Label: value</c>, except
  /// <c>CPU Cores: 8 / CPU Threads: 16</c>, which holds two fields.
  /// </summary>
  /// <param name="output">Command output.</param>
  /// <returns>Values keyed by snake_case label, without runtime values.</returns>
  public static Dictionary<string, string> Parse(string output)
  {
    var values = new Dictionary<string, string>(StringComparer.Ordinal);

    foreach (var line in output.Split('\n', StringSplitOptions.TrimEntries))
    {
      foreach (var field in line.Split(" / ", StringSplitOptions.TrimEntries))
      {
        var separator = field.IndexOf(": ", StringComparison.Ordinal);
        if (separator <= 0)
          continue;

        var key = ToKey(field[..separator]);
        var value = field[(separator + 2)..].Trim();
        if (key.Length > 0 && value.Length > 0 && !DynamicKeys.Contains(key))
          values[key] = value;
      }
    }

    return values;
  }

  /// <summary>
  /// Converts a label such as "CPU Max Frequency" to <c>cpu_max_frequency</c>.
  /// </summary>
  /// <param name="label">Label to convert.</param>
  /// <returns>snake_case key.</returns>
  private static string ToKey(string label) =>
    NonAlphanumeric().Replace(label.ToLowerInvariant(), "_").Trim('_');

  /// <summary>
  /// Runs <c>batocera-info</c> and parses its output.
  /// </summary>
  /// <param name="logger">Logger instance.</param>
  /// <returns>Parsed values, or empty if the command failed.</returns>
  private static Dictionary<string, string> Load(ILogger logger)
  {
    try
    {
      using var process =
        Process.Start(
          new ProcessStartInfo("batocera-info")
          {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
          }
        ) ?? throw new InvalidOperationException("Could not start batocera-info");

      // Read output before waiting, so a full pipe can't block the process.
      var stdout = process.StandardOutput.ReadToEndAsync();
      if (!process.WaitForExit(TimeSpan.FromSeconds(10)))
      {
        process.Kill();
        throw new TimeoutException("batocera-info timed out");
      }

      return Parse(stdout.Result);
    }
    catch (Exception ex)
    {
      LogLoadFailed(logger, ex);
      return [];
    }
  }

  /// <summary>
  /// Reads and parses a file, returning a fallback if it can't be read.
  /// </summary>
  /// <param name="path">File path.</param>
  /// <param name="parse">Parser for the file's lines.</param>
  /// <param name="fallback">Value returned if the file can't be read.</param>
  /// <returns>Parsed value, or <paramref name="fallback"/>.</returns>
  private static T ReadLines<T>(string path, Func<IEnumerable<string>, T> parse, T fallback)
  {
    try
    {
      return parse(File.ReadLines(path));
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      return fallback;
    }
  }

  [GeneratedRegex("[^a-z0-9]+")]
  private static partial Regex NonAlphanumeric();

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read host info from batocera-info")]
  private static partial void LogLoadFailed(ILogger logger, Exception exception);
}
