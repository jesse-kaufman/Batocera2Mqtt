using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features.Device;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Common;

public sealed class DeviceState(MqttConnection mqtt, DeviceIdentity deviceIdentity)
{
  /// <summary>
  /// State of main sensor on Batocera device.
  /// </summary>
  public DeviceStatus State { get; private set; } = DeviceStatus.Idle;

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
    DeviceStatus? newState,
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

    return mqtt.PublishJsonAsync(
      deviceIdentity.StateTopic,
      new DeviceStatePayload(State, Attributes),
      AppJsonContext.Default.DeviceStatePayload,
      true,
      ct
    );
  }
}
