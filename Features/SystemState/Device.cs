using System.Threading.Channels;
using Batocera2Mqtt.Features.SystemState.Models;

namespace Batocera2Mqtt.Features.SystemState;

public sealed class Device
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
  public DeviceAttributes Attributes { get; private set; } = new();

  /// <summary>
  /// Updates main device sensor.
  /// </summary>
  /// <param name="newState">New device status.</param>
  /// <param name="mutate">Function for mutating attributes.</param>
  public void Update(DeviceState? newState, Func<DeviceAttributes, DeviceAttributes> mutate)
  {
    if (newState is not null)
      State = newState.Value;

    Attributes = mutate(Attributes) with
    {
      Timestamp = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
    };

    _changes.Writer.TryWrite(new DeviceStatePayload(State, Attributes));
  }
}
