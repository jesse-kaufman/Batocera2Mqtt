namespace Batocera2Mqtt.Features.Device.Models;

public sealed record DeviceAttributes(
  string? RomPath = null,
  string? RomFilename = null,
  string? CurrentGame = null,
  string? SystemId = null,
  string? SystemName = null,
  string? SystemIcon = null,
  bool? Screensaver = null,
  string? Timestamp = null
);
