using System.Diagnostics.CodeAnalysis;
using Batocera2Mqtt;
using Batocera2Mqtt.Common;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features;
using Batocera2Mqtt.Features.Achievements;
using Batocera2Mqtt.Features.Controllers;
using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Features.Device;
using Batocera2Mqtt.Features.Device.Models;
using Batocera2Mqtt.Features.Screensaver;
using Batocera2Mqtt.Features.Settings;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);
var services = builder.Services;

// Add services
services.AddHostedService<MqttWorker>().AddHostedService<StdinEventListener>();

// Add MQTT connection and abstraction
services
  .AddSingleton<MqttConnection>()
  .AddSingleton<EventDispatcher>()
  .AddSingleton<DiscoveryPublisher>();

// Add device feature
services.AddSingleton<DeviceIdentity>().AddSingleton<DeviceState>();

// Add other features
services
  .AddSingleton<SystemCatalog>()
  .AddSingleton<IFeature, AchievementsFeature>()
  .AddSingleton<IFeature, ControllersFeature>()
  .AddSingleton<IFeature, CurrentGameFeature>()
  .AddSingleton<IFeature, DeviceFeature>()
  .AddSingleton<IFeature, ScreensaverFeature>()
  .AddSingleton<IFeature, SettingsFeature>();

// Setup AppSettings validators

AddValidatedOptions<AppOptions, AppOptionsValidator>(
  services.AddOptions<AppOptions>().BindConfiguration(AppOptions.SectionName)
);
AddValidatedOptions<DiscoveryOptions, DiscoveryOptionsValidator>(
  services.AddOptions<DiscoveryOptions>().BindConfiguration(DiscoveryOptions.SectionName)
);
AddValidatedOptions<MqttOptions, MqttOptionsValidator>(
  services.AddOptions<MqttOptions>().BindConfiguration(MqttOptions.SectionName)
);

// Sets up validators for AppSettings sections without relying on reflection for typing.
void AddValidatedOptions<
  [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TOptions,
  [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TValidator
>(OptionsBuilder<TOptions> options)
  where TOptions : class
  where TValidator : class, IValidateOptions<TOptions>
{
  services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
  options.ValidateOnStart();
  services.AddSingleton(sp => sp.GetRequiredService<IOptions<TOptions>>().Value);
}

builder.Build().Run();
