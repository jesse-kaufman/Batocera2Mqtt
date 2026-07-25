using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features.Device;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Common;

public sealed class DeviceState(MqttConnection mqtt, DeviceIdentity deviceIdentity)
{
  private DeviceAttributes _attrs = new();
  private DeviceStatus _state = DeviceStatus.Idle;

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
      _state = newState.Value;
    _attrs = mutate(_attrs) with { Timestamp = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:sszzz") };
    return mqtt.PublishJsonAsync(
      deviceIdentity.StateTopic,
      new DeviceStatePayload(_state, _attrs),
      AppJsonContext.Default.DeviceStatePayload,
      retain: true,
      ct
    );
  }
}
