using System.Globalization;
using System.Text.RegularExpressions;

namespace Batocera2Mqtt.Features.SystemStats;

/// <summary>
/// A temperature reading found in hwmon.
/// </summary>
/// <param name="Key">Key in <see cref="SystemStatsPayload.Temperatures"/> and the entity ID suffix.</param>
/// <param name="Name">Entity name shown in Home Assistant.</param>
/// <param name="InputPath">Path to the hwmon <c>temp*_input</c> file (millidegrees C).</param>
/// <param name="EnabledByDefault">Whether the entity is enabled when first discovered.</param>
public sealed record TemperatureSensor(
  string Key,
  string Name,
  string InputPath,
  bool EnabledByDefault
);

/// <summary>
/// Reads system stats from sysfs, procfs and the data partition.
/// </summary>
/// <param name="sysRoot">sysfs root (normally <c>/sys</c>).</param>
/// <param name="procRoot">procfs root (normally <c>/proc</c>).</param>
/// <param name="dataPath">Data partition mount point (normally <c>/userdata</c>).</param>
public sealed partial class SystemStatsReader(string sysRoot, string procRoot, string dataPath)
{
  /// <summary>
  /// Previous CPU counters from <c>/proc/stat</c>, for computing load between reads.
  /// </summary>
  private (long Idle, long Total)? _lastCpu;

  /// <summary>
  /// Temperature sensors found in hwmon at startup.
  /// </summary>
  public IReadOnlyList<TemperatureSensor> TemperatureSensors { get; } =
    FindTemperatureSensors(Path.Combine(sysRoot, "class", "hwmon"));

  /// <summary>
  /// Reads current stats. CPU load is null on the first read, since it needs two samples.
  /// </summary>
  /// <returns>Stats payload.</returns>
  public SystemStatsPayload Read()
  {
    var (memTotalKb, memAvailableKb) = ReadMemory();
    var (diskFree, diskTotal) = ReadDisk();
    var load = ReadLoadAvg();

    return new SystemStatsPayload
    {
      Temperatures = ReadTemperatures(),
      CpuLoad = ReadCpuLoad(),
      Load1 = load?.Load1,
      Load5 = load?.Load5,
      Load15 = load?.Load15,
      MemoryUsedPercent =
        memTotalKb > 0 ? Math.Round(100.0 * (memTotalKb - memAvailableKb) / memTotalKb, 1) : null,
      MemoryAvailableMb = memTotalKb > 0 ? memAvailableKb / 1024 : null,
      MemoryTotalMb = memTotalKb > 0 ? memTotalKb / 1024 : null,
      DiskFreeGib = diskTotal > 0 ? Math.Round(diskFree / 1073741824.0, 1) : null,
      DiskTotalGib = diskTotal > 0 ? Math.Round(diskTotal / 1073741824.0, 1) : null,
      DiskUsedPercent =
        diskTotal > 0 ? Math.Round(100.0 * (diskTotal - diskFree) / diskTotal, 1) : null,
    };
  }

  /// <summary>
  /// Reads each temperature sensor, rounded to whole degrees. Sensors that fail
  /// to read are left out.
  /// </summary>
  /// <returns>Temperatures in °C by sensor key.</returns>
  private Dictionary<string, int> ReadTemperatures()
  {
    var temperatures = new Dictionary<string, int>(StringComparer.Ordinal);
    foreach (var sensor in TemperatureSensors)
    {
      if (TryReadLong(sensor.InputPath, out var milliDegrees))
        temperatures[sensor.Key] = (int)Math.Round(milliDegrees / 1000.0);
    }

    return temperatures;
  }

  /// <summary>
  /// Computes CPU load since the previous read from <c>/proc/stat</c>.
  /// </summary>
  /// <returns>Load in percent, or null on the first read or if it can't be read.</returns>
  private double? ReadCpuLoad()
  {
    string? line;
    try
    {
      line = File.ReadLines(Path.Combine(procRoot, "stat")).FirstOrDefault();
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      return null;
    }

    var current = ParseCpuLine(line);
    if (current is null)
      return null;

    var previous = _lastCpu;
    _lastCpu = current;
    return previous is null ? null : CpuLoadBetween(previous.Value, current.Value);
  }

  /// <summary>
  /// Reads total and available memory from <c>/proc/meminfo</c>.
  /// </summary>
  /// <returns>Total and available memory in kB, or zeroes if unreadable.</returns>
  private (long TotalKb, long AvailableKb) ReadMemory()
  {
    try
    {
      return ParseMemInfo(File.ReadAllText(Path.Combine(procRoot, "meminfo")));
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      return (0, 0);
    }
  }

  /// <summary>
  /// Reads load averages from <c>/proc/loadavg</c>.
  /// </summary>
  /// <returns>1, 5 and 15 minute load averages, or null if unreadable.</returns>
  private (double Load1, double Load5, double Load15)? ReadLoadAvg() =>
    ParseLoadAvg(ReadTrimmed(Path.Combine(procRoot, "loadavg")));

  /// <summary>
  /// Reads free and total space on the data partition.
  /// </summary>
  /// <returns>Free and total bytes, or zeroes if unreadable.</returns>
  private (long Free, long Total) ReadDisk()
  {
    try
    {
      var drive = new DriveInfo(dataPath);
      return (drive.AvailableFreeSpace, drive.TotalSize);
    }
    catch (Exception ex)
      when (ex is IOException or UnauthorizedAccessException or ArgumentException)
    {
      return (0, 0);
    }
  }

  /// <summary>
  /// Parses the aggregate <c>cpu</c> line of <c>/proc/stat</c>.
  /// </summary>
  /// <param name="line">First line of <c>/proc/stat</c>.</param>
  /// <returns>Idle (idle + iowait) and total (user..steal) jiffies, or null if invalid.</returns>
  internal static (long Idle, long Total)? ParseCpuLine(string? line)
  {
    if (line?.StartsWith("cpu ", StringComparison.Ordinal) != true)
      return null;

    var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (fields.Length < 9)
      return null;

    // user nice system idle iowait irq softirq steal (guest is already in user)
    long total = 0;
    for (var i = 1; i <= 8; i++)
    {
      if (!long.TryParse(fields[i], CultureInfo.InvariantCulture, out var value))
        return null;
      total += value;
    }

    var idle =
      long.Parse(fields[4], CultureInfo.InvariantCulture)
      + long.Parse(fields[5], CultureInfo.InvariantCulture);
    return (idle, total);
  }

  /// <summary>
  /// Computes CPU load between two <c>/proc/stat</c> samples.
  /// </summary>
  /// <param name="previous">Earlier sample.</param>
  /// <param name="current">Later sample.</param>
  /// <returns>Load in percent (one decimal), or null if no time passed.</returns>
  internal static double? CpuLoadBetween(
    (long Idle, long Total) previous,
    (long Idle, long Total) current
  )
  {
    var total = current.Total - previous.Total;
    var idle = current.Idle - previous.Idle;
    return total <= 0 ? null : Math.Round(100.0 * (total - idle) / total, 1);
  }

  /// <summary>
  /// Parses the first three fields of <c>/proc/loadavg</c>.
  /// </summary>
  /// <param name="loadavg">File contents (e.g. <c>0.52 0.58 0.59 1/345 12345</c>).</param>
  /// <returns>1, 5 and 15 minute load averages, or null if invalid.</returns>
  internal static (double Load1, double Load5, double Load15)? ParseLoadAvg(string? loadavg)
  {
    var fields = loadavg?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (fields is null || fields.Length < 3)
      return null;

    return
      double.TryParse(fields[0], CultureInfo.InvariantCulture, out var load1)
      && double.TryParse(fields[1], CultureInfo.InvariantCulture, out var load5)
      && double.TryParse(fields[2], CultureInfo.InvariantCulture, out var load15)
      ? (load1, load5, load15)
      : null;
  }

  /// <summary>
  /// Parses <c>MemTotal</c> and <c>MemAvailable</c> from <c>/proc/meminfo</c>.
  /// </summary>
  /// <param name="meminfo">File contents.</param>
  /// <returns>Total and available memory in kB (zero if missing).</returns>
  internal static (long TotalKb, long AvailableKb) ParseMemInfo(string meminfo)
  {
    long total = 0;
    long available = 0;

    foreach (var line in meminfo.Split('\n'))
    {
      var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      if (fields.Length < 2 || !long.TryParse(fields[1], CultureInfo.InvariantCulture, out var kb))
        continue;

      if (fields[0] == "MemTotal:")
        total = kb;
      else if (fields[0] == "MemAvailable:")
        available = kb;
    }

    return (total, available);
  }

  /// <summary>
  /// Scans hwmon for temperature inputs. Common CPU/GPU/NVMe readings get
  /// friendly names and are enabled; everything else is discovered but disabled.
  /// Per-core <c>coretemp</c>, ACPI thermal zone and network chip readings are skipped.
  /// </summary>
  /// <param name="hwmonDir">Path to <c>/sys/class/hwmon</c>.</param>
  /// <returns>Sensors found, in a stable order.</returns>
  internal static List<TemperatureSensor> FindTemperatureSensors(string hwmonDir)
  {
    var sensors = new List<TemperatureSensor>();
    if (!Directory.Exists(hwmonDir))
      return sensors;

    var usedKeys = new HashSet<string>(StringComparer.Ordinal);

    // hwmonN numbering can change between boots, so keys come from the chip
    // name and label rather than the directory.
    var chips = Directory
      .EnumerateDirectories(hwmonDir)
      .Concat(Directory.EnumerateFileSystemEntries(hwmonDir).Where(IsSymlinkedDirectory))
      .Distinct(StringComparer.Ordinal)
      .OrderBy(d => d, StringComparer.Ordinal);

    foreach (var chipDir in chips)
    {
      var chip = ReadTrimmed(Path.Combine(chipDir, "name"));
      if (chip is null)
        continue;

      var inputs = Directory
        .EnumerateFiles(chipDir, "temp*_input")
        .OrderBy(f => f.Length)
        .ThenBy(f => f, StringComparer.Ordinal);

      foreach (var input in inputs)
      {
        var label =
          ReadTrimmed(input[..^"_input".Length] + "_label")
          ?? Path.GetFileName(input)[..^"_input".Length];

        var classified = Classify(chip, label);
        if (classified is null)
          continue;

        var (baseKey, name, enabled) = classified.Value;
        var key = baseKey;
        for (var n = 2; !usedKeys.Add(key); n++)
          key = $"{baseKey}_{n}";

        if (key != baseKey)
          name = $"{name} {key[(baseKey.Length + 1)..]}";

        sensors.Add(new TemperatureSensor(key, name, input, enabled));
      }
    }

    return sensors;
  }

  /// <summary>
  /// Picks a key, name and default enablement for a hwmon reading.
  /// </summary>
  /// <param name="chip">Chip name from hwmon <c>name</c>.</param>
  /// <param name="label">Reading label (e.g. <c>Tctl</c>), or <c>tempN</c>.</param>
  /// <returns>Key, entity name and enabled flag, or null to skip the reading.</returns>
  internal static (string Key, string Name, bool Enabled)? Classify(string chip, string label) =>
    (chip, label) switch
    {
      ("k10temp", "Tctl") => ("cpu", "CPU temperature", true),
      ("coretemp", _) when label.StartsWith("Package id", StringComparison.Ordinal) => (
        "cpu",
        "CPU temperature",
        true
      ),
      ("coretemp", _) => null,
      // Board, Wi-Fi and Ethernet chip readings aren't useful to surface.
      ("acpitz", _) => null,
      _ when chip.StartsWith("iwlwifi", StringComparison.Ordinal) => null,
      _ when chip.StartsWith("r8169", StringComparison.Ordinal) => null,
      ("amdgpu", "edge") => ("gpu", "GPU temperature", true),
      ("nvme", "Composite") => ("nvme", "NVMe temperature", true),
      _ => (ToKey($"{chip}_{label}"), $"{chip} {label} temperature", false),
    };

  /// <summary>
  /// Returns whether <paramref name="path"/> is a symlink to a directory
  /// (hwmon entries are symlinks into <c>/sys/devices</c>).
  /// </summary>
  /// <param name="path">Path to check.</param>
  /// <returns>True for a symlinked directory.</returns>
  private static bool IsSymlinkedDirectory(string path) =>
    new FileInfo(path).LinkTarget is not null && Directory.Exists(path);

  /// <summary>
  /// Reads a number from a sysfs file.
  /// </summary>
  /// <param name="path">File path.</param>
  /// <param name="value">Parsed value.</param>
  /// <returns>True if read and parsed.</returns>
  private static bool TryReadLong(string path, out long value)
  {
    value = 0;
    var text = ReadTrimmed(path);
    return text is not null && long.TryParse(text, CultureInfo.InvariantCulture, out value);
  }

  /// <summary>
  /// Reads and trims a small text file.
  /// </summary>
  /// <param name="path">File path.</param>
  /// <returns>Trimmed contents, or null if missing, unreadable or empty.</returns>
  private static string? ReadTrimmed(string path)
  {
    try
    {
      var text = File.ReadAllText(path).Trim();
      return text.Length > 0 ? text : null;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      return null;
    }
  }

  /// <summary>
  /// Converts text to a snake_case key.
  /// </summary>
  /// <param name="text">Text to convert.</param>
  /// <returns>snake_case key.</returns>
  private static string ToKey(string text) =>
    NonAlphanumeric().Replace(text.ToLowerInvariant(), "_").Trim('_');

  [GeneratedRegex("[^a-z0-9]+")]
  private static partial Regex NonAlphanumeric();
}
