using Microsoft.Extensions.Options;

namespace Batocera2Mqtt.Daemon.Discovery;

[OptionsValidator]
public sealed partial class DiscoveryOptionsValidator : IValidateOptions<DiscoveryOptions>;
