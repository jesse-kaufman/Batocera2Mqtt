using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace Batocera2Mqtt.Daemon.EmulationStation;

/// <summary>
/// Builds EmulationStation API game IDs.
/// </summary>
public static class GameId
{
  /// <summary>
  /// Gets the API game ID for a ROM path. EmulationStation uses the lowercase
  /// hex MD5 of the full ROM path.
  /// </summary>
  /// <param name="romPath">Full path to the ROM, as sent in event args.</param>
  /// <returns>32-character lowercase hex game ID.</returns>
  [SuppressMessage(
    "Security",
    "CA5351:Do Not Use Broken Cryptographic Algorithms",
    Justification = "Not used for security; must match the ID EmulationStation generates."
  )]
  public static string FromPath(string romPath) =>
    Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(romPath)));
}
