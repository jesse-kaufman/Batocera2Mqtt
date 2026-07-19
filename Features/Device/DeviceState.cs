using Batocera2Mqtt.Common.Json;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Features.Device;

public sealed class DeviceState(MqttConnection mqtt)
{
  private DeviceAttributes _attrs = new();
  private string _state = "idle";

  public Task UpdateAsync(
    string? newState,
    Func<DeviceAttributes, DeviceAttributes> mutate,
    CancellationToken ct
  )
  {
    if (newState is not null)
      _state = newState;
    _attrs = mutate(_attrs) with { Timestamp = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:sszzz") };
    return mqtt.PublishJsonAsync(
      "batocera/state",
      new DeviceStatePayload(_state, _attrs),
      AppJsonContext.Default.DeviceStatePayload,
      retain: true,
      ct
    );
  }
}
