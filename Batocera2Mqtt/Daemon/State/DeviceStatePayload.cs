using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Daemon.State;

public sealed record DeviceStatePayload(DeviceState State, DeviceAttributes Attributes);
