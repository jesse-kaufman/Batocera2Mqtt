using System.Net;
using System.Net.Sockets;
using System.Reflection;

namespace Batocera2Mqtt.Daemon.Models;

/// <summary>
/// Device block embedded in every discovery payload, tying the entities together
/// as one device in Home Assistant. Property names must match Home Assistant's
/// device schema exactly; unknown keys cause discovery to be rejected.
/// </summary>
public sealed record DeviceInfo
{
  /// <summary>
  /// Identifiers Home Assistant uses to recognize this device. A single id is
  /// enough, but the schema requires a list.
  /// </summary>
  public IReadOnlyList<string> Identifiers { get; }

  /// <summary>
  /// Device name shown in Home Assistant.
  /// </summary>
  public string Name { get; }

  public string Manufacturer { get; } = "Batocera2MQTT";

  public string Model { get; }

  /// <summary>
  /// Batocera2MQTT version, stamped into the assembly from package.json at build time.
  /// </summary>
  public string SwVersion { get; } =
    typeof(DeviceInfo)
      .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
      ?.InformationalVersion
    ?? "unknown";

  public string HwVersion { get; }

  public Uri ConfigurationUrl { get; }

  /// <param name="deviceId">Device ID.</param>
  /// <param name="name">Device name.</param>
  /// <param name="webApiPort">ES web API port, for the configuration URL.</param>
  /// <param name="model">Hardware model, or the OS name when unknown.</param>
  /// <param name="osVersion">Batocera version.</param>
  public DeviceInfo(string deviceId, string name, int webApiPort, string model, string osVersion)
  {
    Identifiers = [deviceId];
    Name = name;
    Model = model;
    HwVersion = osVersion;
    ConfigurationUrl = new Uri($"http://{GetLocalIPAddress()}:{webApiPort}");
  }

  /// <summary>
  /// Finds the machine's LAN-facing IPv4 address by opening a UDP socket to a
  /// public address (no packets are sent) and reading the local endpoint the OS
  /// selects for routing. Falls back to loopback if none can be determined.
  /// </summary>
  /// <returns>The local IPv4 address, or "127.0.0.1" if it could not be determined.</returns>
  private static string GetLocalIPAddress()
  {
    try
    {
      using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
      socket.Connect("8.8.8.8", 65530);
      return (socket.LocalEndPoint as IPEndPoint)?.Address.ToString() ?? "127.0.0.1";
    }
    catch (SocketException)
    {
      return "127.0.0.1";
    }
  }
}
