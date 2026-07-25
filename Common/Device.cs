using System.Diagnostics;
using System.Text.Json;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Common;

public sealed class Device(MqttConnection mqtt, DeviceIdentity deviceIdentity)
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
  public async Task UpdateAsync(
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

    await mqtt.PublishJsonAsync(
      deviceIdentity.StateTopic,
      new DeviceStatePayload(State, Attributes),
      AppJsonContext.Default.DeviceStatePayload,
      true,
      ct
    );
  }
}
