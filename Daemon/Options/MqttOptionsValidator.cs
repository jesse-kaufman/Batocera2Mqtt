using Batocera2Mqtt.Mqtt;
using Microsoft.Extensions.Options;

namespace Batocera2Mqtt.Daemon.Options;

[OptionsValidator]
public sealed partial class MqttOptionsValidator : IValidateOptions<MqttOptions> { }
