using Microsoft.Extensions.Options;

namespace Batocera2Mqtt.Daemon.Options;

[OptionsValidator]
public sealed partial class DiscoveryOptionsValidator : IValidateOptions<DiscoveryOptions> { }
