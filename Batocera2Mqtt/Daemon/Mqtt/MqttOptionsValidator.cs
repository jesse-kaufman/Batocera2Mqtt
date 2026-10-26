using Microsoft.Extensions.Options;

namespace Batocera2Mqtt.Daemon.Mqtt;

[OptionsValidator]
public sealed partial class MqttOptionsValidator : IValidateOptions<MqttOptions>;
