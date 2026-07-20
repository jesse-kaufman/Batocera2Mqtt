using System.Diagnostics.CodeAnalysis;
using Batocera2Mqtt;
using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features;
using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Features.Device;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton<MqttConnection>();
builder.Services.AddSingleton<EventDispatcher>();
builder.Services.AddSingleton<ISensorFeature, CurrentGameFeature>();
builder.Services.AddHostedService<MqttWorker>();
builder.Services.AddHostedService<StdinEventListener>();
builder.Services.AddSingleton<SystemCatalog>();
builder.Services.AddSingleton<DeviceState>();
builder.Services.AddSingleton<ISensorFeature, DeviceFeature>();
builder.Services.AddSingleton<DiscoveryPublisher>();
builder.Services.AddSingleton<DeviceIdentity>();

void AddValidatedOptions<
  [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TOptions,
  [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TValidator
>(OptionsBuilder<TOptions> options)
  where TOptions : class
  where TValidator : class, IValidateOptions<TOptions>
{
  builder.Services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
  options.ValidateOnStart();
  builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<TOptions>>().Value);
}

AddValidatedOptions<AppOptions, AppOptionsValidator>(
  builder.Services.AddOptions<AppOptions>().BindConfiguration(AppOptions.SectionName)
);
AddValidatedOptions<DiscoveryOptions, DiscoveryOptionsValidator>(
  builder.Services.AddOptions<DiscoveryOptions>().BindConfiguration(DiscoveryOptions.SectionName)
);
AddValidatedOptions<MqttOptions, MqttOptionsValidator>(
  builder.Services.AddOptions<MqttOptions>().BindConfiguration(MqttOptions.SectionName)
);

Console.WriteLine(
  $"Mqtt:Password in config: {(builder.Configuration["Mqtt:Password"] is null ? "MISSING" : "present")}"
);

Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");

builder.Build().Run();
