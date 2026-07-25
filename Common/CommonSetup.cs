using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Common;

public static class CommonSetup
{
  public static IServiceCollection AddCommon(this IServiceCollection services) =>
    services.AddSingleton<DeviceIdentity>().AddSingleton<Device>().AddSingleton<SystemCatalog>();
}
