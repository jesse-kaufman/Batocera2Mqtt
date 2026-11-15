using System.Threading.Channels;
using Batocera2Mqtt.Daemon.Host;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Daemon.State;

/// <summary>
/// Current state of the Batocera device.
/// </summary>
/// <param name="marker">Marker recording whether the screensaver is running, for restarts.</param>
/// <param name="hostInfo">Static host info, for the <c>host</c> attribute.</param>
public sealed class Device(ScreensaverMarker marker, HostInfo hostInfo)
{
  /// <summary>
  /// Pending state change. Bounded to one item so rapid updates collapse
  /// to the most recent payload.
  /// </summary>
  private readonly Channel<DeviceStatePayload> _changes = Channel.CreateBounded<DeviceStatePayload>(
    new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest }
  );

  /// <summary>
  /// Stream of state changes awaiting publication.
  /// </summary>
  public ChannelReader<DeviceStatePayload> Changes => _changes.Reader;

  /// <summary>
  /// State of main sensor on Batocera device.
  /// </summary>
  public DeviceState State { get; private set; } = DeviceState.Idle;

  /// <summary>
  /// Attributes on main sensor of Batocera device.
  /// </summary>
  public DeviceAttributes Attributes { get; private set; } =
    new() { Host = hostInfo.ToAttributes() };

  /// <summary>
  /// Updates main device sensor.
  /// </summary>
  /// <param name="newState">New device status.</param>
  /// <param name="mutate">Function for mutating attributes.</param>
  public void Update(DeviceState? newState, Func<DeviceAttributes, DeviceAttributes> mutate)
  {
    if (newState is not null)
      State = newState.Value;

    var wasScreensaver = Attributes.Screensaver;
    Attributes = mutate(Attributes);

    if (Attributes.Screensaver != wasScreensaver)
      marker.Set(Attributes.Screensaver);

    _changes.Writer.TryWrite(new DeviceStatePayload(State, Attributes));
  }
}
