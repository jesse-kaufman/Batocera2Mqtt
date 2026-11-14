using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Features.SystemStats;

/// <summary>
/// Payload published on the stats topic. Values that can't be read are null
/// and left out.
/// </summary>
public sealed record SystemStatsPayload
{
  /// <summary>
  /// Temperatures in °C, keyed by <see cref="TemperatureSensor.Key"/>.
  /// </summary>
  public required IReadOnlyDictionary<string, int> Temperatures { get; init; }

  /// <summary>
  /// CPU load in percent since the previous read.
  /// </summary>
  public double? CpuLoad { get; init; }

  public double? MemoryUsedPercent { get; init; }
  public long? MemoryAvailableMb { get; init; }
  public long? MemoryTotalMb { get; init; }

  public double? DiskFreeGib { get; init; }
  public double? DiskTotalGib { get; init; }
  public double? DiskUsedPercent { get; init; }

  /// <summary>
  /// Static host details from <c>batocera-info</c>.
  /// </summary>
  public required IReadOnlyDictionary<string, string> Host { get; init; }
}

/// <summary>
/// JSON serializer context for the stats payload.
/// </summary>
[JsonSourceGenerationOptions(
  PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
  DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
)]
[JsonSerializable(typeof(SystemStatsPayload))]
public sealed partial class SystemStatsJsonContext : JsonSerializerContext;
