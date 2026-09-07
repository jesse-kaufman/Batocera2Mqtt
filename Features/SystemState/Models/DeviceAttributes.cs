using System.Collections.Immutable;

namespace Batocera2Mqtt.Features.SystemState.Models;

/// <summary>
/// Model of data sent as MQTT attributes.
/// </summary>
public sealed record DeviceAttributes
{
  public string? Timestamp { get; init; }
  public string? RomPath { get; init; }
  public string? RomFilename { get; init; }
  public string? CurrentGame { get; init; }
  public string? SelectedGame { get; init; }
  public string? SystemId { get; init; }
  public string? SystemName { get; init; }
  public string? SystemIcon { get; init; }
  public bool? Screensaver { get; init; }
  public DateTime? LastGameStart { get; init; }
  public DateTime? LastGameEnd { get; init; }
  public ImmutableSortedDictionary<string, string> ConnectedControllers { get; init; } =
    ImmutableSortedDictionary<string, string>.Empty;
  public int ControllerCount => ConnectedControllers.Count;
  public string? LastAchievement { get; init; }
  public DateTime? LastAchievementAt { get; init; }
  public DateTime? LastSettingsChange { get; init; }
  public DateTime? LastControlMappingChange { get; init; }
}
