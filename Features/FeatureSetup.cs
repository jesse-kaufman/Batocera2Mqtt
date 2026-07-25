namespace Batocera2Mqtt.Features;

public static class FeatureSetup
{
  /// <summary>
  /// Registers features in service collection.
  /// </summary>
  /// <param name="services">Service collection.</param>
  public static IServiceCollection AddFeatures(this IServiceCollection services) =>
    services
      .AddSingleton<IFeature, AchievementsFeature>()
      .AddSingleton<IFeature, ControllersFeature>()
      .AddSingleton<IFeature, CurrentGameFeature>()
      .AddSingleton<IFeature, DeviceStatusFeature>()
      .AddSingleton<IFeature, PowerFeature>()
      .AddSingleton<IFeature, ScreensaverFeature>()
      .AddSingleton<IFeature, SettingsFeature>();
}
