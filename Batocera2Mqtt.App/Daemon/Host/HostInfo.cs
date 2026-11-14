using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Batocera2Mqtt.Daemon.Host;

/// <summary>
/// Static host details from <c>batocera-info</c> (model, CPU, kernel, display,
/// etc.), read once on first use.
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

  [GeneratedRegex("[^a-z0-9]+")]
  private static partial Regex NonAlphanumeric();

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read host info from batocera-info")]
  private static partial void LogLoadFailed(ILogger logger, Exception exception);
}
