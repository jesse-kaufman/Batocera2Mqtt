namespace Batocera2Mqtt.Daemon.Discovery.Models;

/// <summary>
/// Button definition containing sensor ID and discovery configuration.
/// </summary>
/// <param name="Id">Button ID.</param>
/// <param name="Discovery">Button discovery configuration.</param>
public sealed record ButtonDefinition(string Id, DiscoveryButton Discovery);
