using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Features.Device.Models;

public sealed record DeviceStatePayload(DeviceStatus State, DeviceAttributes Attributes);
