using Batocera2Mqtt.Daemon.Host;
using Batocera2Mqtt.Features.SystemStats;

namespace Batocera2Mqtt.Tests.SystemStats;

public sealed class SystemStatsTests : IDisposable
{
  private readonly string _root = Directory.CreateTempSubdirectory("b2m-stats-").FullName;

  public void Dispose() => Directory.Delete(_root, recursive: true);

  private const string BatoceraInfoOutput = """
    Model: SER8
    System: Linux 6.18.16
    Architecture: x86_64
    CPU Model: AMD Ryzen 7 8745HS w/ Radeon 780M Graphics
    CPU Cores: 8 / CPU Threads: 16
    CPU Max Frequency: 4966 MHz
    CPU Features: avx2 sse4_1
    CPU X86-64 version: 4
    Ryzen Mobile TDP: 54W
    Temperature: 36°C
    Available Memory: 24982/27837 MB
    Display Server: xorg
    Display Compositor: openbox
    Display Output: HDMI-1
    Display Resolution: 1920x1080
    Display Refresh Rate: 60.00Hz
    Data Partition Format: ext4
    Data Partition Available Space: 101G
    Network IP Address: 192.168.22.13
    """;

  [Fact]
  public void HostInfo_parses_batocera_info_output()
  {
    var values = HostInfo.Parse(BatoceraInfoOutput);

    Assert.Equal("SER8", values["model"]);
    Assert.Equal("Linux 6.18.16", values["system"]);
    Assert.Equal("AMD Ryzen 7 8745HS w/ Radeon 780M Graphics", values["cpu_model"]);
    Assert.Equal("8", values["cpu_cores"]);
    Assert.Equal("16", values["cpu_threads"]);
    Assert.Equal("4966 MHz", values["cpu_max_frequency"]);
    Assert.Equal("4", values["cpu_x86_64_version"]);
    Assert.Equal("54W", values["ryzen_mobile_tdp"]);
    Assert.Equal("1920x1080", values["display_resolution"]);
    Assert.Equal("192.168.22.13", values["network_ip_address"]);
  }

  [Fact]
  public void HostInfo_parses_os_release()
  {
    var (name, version) = HostInfo.ParseOsRelease([
      "NAME=batocera.linux",
      "PRETTY_NAME=\"batocera.linux 41\"",
      "VERSION=41",
    ]);

    Assert.Equal("batocera.linux", name);
    Assert.Equal("41", version);
  }

  [Fact]
  public void HostInfo_parses_os_release_without_pretty_name()
  {
    Assert.Equal((null, null), HostInfo.ParseOsRelease(["NAME=batocera.linux"]));
  }

  [Fact]
  public void HostInfo_parses_boot_time()
  {
    var bootTime = HostInfo.ParseBootTime(["cpu  1 2 3 4", "btime 1700000000", "processes 42"]);

    Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), bootTime);
  }

  [Fact]
  public void HostInfo_parses_missing_boot_time_as_null()
  {
    Assert.Null(HostInfo.ParseBootTime(["cpu  1 2 3 4"]));
  }

  [Fact]
  public void HostInfo_leaves_out_runtime_values()
  {
    var values = HostInfo.Parse(BatoceraInfoOutput);

    Assert.DoesNotContain("temperature", values.Keys);
    Assert.DoesNotContain("available_memory", values.Keys);
    Assert.DoesNotContain("data_partition_available_space", values.Keys);
  }

  [Fact]
  public void ParseMemInfo_reads_total_and_available()
  {
    const string meminfo = """
      MemTotal:       28505000 kB
      MemFree:        20000000 kB
      MemAvailable:   25581000 kB
      Buffers:          100000 kB
      """;

    Assert.Equal((28505000L, 25581000L), SystemStatsReader.ParseMemInfo(meminfo));
  }

  [Fact]
  public void CpuLoad_is_computed_between_samples()
  {
    // user nice system idle iowait irq softirq steal guest guest_nice
    var first = SystemStatsReader.ParseCpuLine("cpu  100 0 100 700 100 0 0 0 0 0");
    var second = SystemStatsReader.ParseCpuLine("cpu  200 0 200 1300 200 0 0 0 0 0");

    Assert.Equal((800L, 1000L), first);
    Assert.Equal((1500L, 1900L), second);

    // 900 jiffies passed, 700 idle (600 idle + 100 iowait) => 22.2% busy
    Assert.Equal(22.2, SystemStatsReader.CpuLoadBetween(first!.Value, second!.Value));
  }

  [Theory]
  [InlineData(null)]
  [InlineData("cpu0 1 2 3 4 5 6 7 8")]
  [InlineData("cpu  1 2 3")]
  public void ParseCpuLine_rejects_invalid_lines(string? line) =>
    Assert.Null(SystemStatsReader.ParseCpuLine(line));

  [Fact]
  public void ParseLoadAvg_reads_three_averages() =>
    Assert.Equal((0.52, 1.5, 12.04), SystemStatsReader.ParseLoadAvg("0.52 1.50 12.04 1/345 12345"));

  [Theory]
  [InlineData(null)]
  [InlineData("0.52 0.58")]
  [InlineData("0.52 abc 0.59 1/345 12345")]
  public void ParseLoadAvg_rejects_invalid_input(string? loadavg) =>
    Assert.Null(SystemStatsReader.ParseLoadAvg(loadavg));

  [Fact]
  public void CpuLoadBetween_returns_null_when_no_time_passed() =>
    Assert.Null(SystemStatsReader.CpuLoadBetween((10, 100), (10, 100)));

  [Theory]
  [InlineData("k10temp", "Tctl", "cpu", true)]
  [InlineData("coretemp", "Package id 0", "cpu", true)]
  [InlineData("amdgpu", "edge", "gpu", true)]
  [InlineData("nvme", "Composite", "nvme", true)]
  [InlineData("nvme", "Sensor 1", "nvme_sensor_1", false)]
  public void Classify_names_known_sensors(string chip, string label, string key, bool enabled)
  {
    var result = SystemStatsReader.Classify(chip, label);

    Assert.NotNull(result);
    Assert.Equal(key, result.Value.Key);
    Assert.Equal(enabled, result.Value.Enabled);
  }

  [Theory]
  [InlineData("coretemp", "Core 3")]
  [InlineData("acpitz", "temp1")]
  [InlineData("iwlwifi_1", "temp1")]
  [InlineData("r8169_0_100:00", "temp1")]
  public void Classify_skips_ignored_sensors(string chip, string label) =>
    Assert.Null(SystemStatsReader.Classify(chip, label));

  [Fact]
  public void FindTemperatureSensors_scans_hwmon_and_dedupes_keys()
  {
    var hwmon = Path.Combine(_root, "class", "hwmon");
    AddChip(hwmon, "hwmon0", "k10temp", ("temp1", "Tctl", 36125), ("temp3", "Tccd1", 34000));
    AddChip(hwmon, "hwmon1", "amdgpu", ("temp1", "edge", 41000));
    AddChip(hwmon, "hwmon2", "nvme", ("temp1", "Composite", 38850));
    AddChip(hwmon, "hwmon3", "nvme", ("temp1", "Composite", 40000));
    AddChip(hwmon, "hwmon4", "acpitz", ("temp1", null, 27800));

    var reader = new SystemStatsReader(_root, _root, _root);
    var sensors = reader.TemperatureSensors.ToDictionary(s => s.Key);

    Assert.Equal(
      ["cpu", "k10temp_tccd1", "gpu", "nvme", "nvme_2"],
      reader.TemperatureSensors.Select(s => s.Key)
    );
    Assert.Equal("CPU temperature", sensors["cpu"].Name);
    Assert.Equal("NVMe temperature 2", sensors["nvme_2"].Name);
    Assert.False(sensors["k10temp_tccd1"].EnabledByDefault);

    var temperatures = reader.Read().Temperatures;
    Assert.Equal(36, temperatures["cpu"]);
    Assert.Equal(41, temperatures["gpu"]);
    Assert.Equal(39, temperatures["nvme"]);
    Assert.False(temperatures.ContainsKey("acpitz_temp1"));
  }

  [Fact]
  public void Read_reports_memory_and_skips_unavailable_values()
  {
    File.WriteAllText(
      Path.Combine(_root, "meminfo"),
      "MemTotal:       28505000 kB\nMemAvailable:   25581000 kB\n"
    );

    var stats = new SystemStatsReader(_root, _root, Path.Combine(_root, "missing")).Read();

    Assert.Equal(10.3, stats.MemoryUsedPercent);
    Assert.Equal(24981, stats.MemoryAvailableMb);
    Assert.Equal(27836, stats.MemoryTotalMb);
    Assert.Null(stats.CpuLoad); // no /proc/stat
    Assert.Empty(stats.Temperatures); // no hwmon
  }

  private static void AddChip(
    string hwmon,
    string dir,
    string name,
    params (string Input, string? Label, int MilliDegrees)[] temps
  )
  {
    var chipDir = Directory.CreateDirectory(Path.Combine(hwmon, dir)).FullName;
    File.WriteAllText(Path.Combine(chipDir, "name"), name + "\n");

    foreach (var (input, label, milliDegrees) in temps)
    {
      File.WriteAllText(Path.Combine(chipDir, $"{input}_input"), $"{milliDegrees}\n");
      if (label is not null)
        File.WriteAllText(Path.Combine(chipDir, $"{input}_label"), label + "\n");
    }
  }
}
