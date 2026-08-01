using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Daemon.State;

public sealed class Device(StatePublisher publisher)
{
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
  /// <param name="ct">Cancellation token.</param>
  public Task UpdateAsync(
    DeviceState? newState,
    Func<DeviceAttributes, DeviceAttributes> mutate,
    CancellationToken ct
  )
  {
    if (newState is not null)
      State = newState.Value;

    Attributes = mutate(Attributes) with
    {
      Timestamp = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
    };

    return publisher.PublishAsync(this, ct);
  }
}
