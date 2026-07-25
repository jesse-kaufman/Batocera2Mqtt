using Batocera2Mqtt.Features.Achievements;
using Batocera2Mqtt.Features.Controllers;
using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Features.DeviceStatus;
using Batocera2Mqtt.Features.Screensaver;
using Batocera2Mqtt.Features.Settings;

namespace Batocera2Mqtt.Features;

public static class FeatureSetup
{
  public static IServiceCollection AddFeatures(this IServiceCollection services) =>
    services
      .AddSingleton<IFeature, AchievementsFeature>()
      .AddSingleton<IFeature, ControllersFeature>()
      .AddSingleton<IFeature, CurrentGameFeature>()
      .AddSingleton<IFeature, DeviceStatusFeature>()
      .AddSingleton<IFeature, ScreensaverFeature>()
      .AddSingleton<IFeature, SettingsFeature>();
}
