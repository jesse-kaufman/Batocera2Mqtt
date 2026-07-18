namespace Batocera2Mqtt.Features.CurrentGame.Models;

public sealed record GameAttributes(
  string RomPath,
  string RomFilename,
  string CurrentGame,
  string SystemId,
  string SystemName,
  string SystemIcon,
  bool Screensaver
);
