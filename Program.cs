using Batocera2Mqtt;
using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features;
using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Features.Device;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton<MqttConnection>();
builder.Services.AddSingleton<EventDispatcher>();
builder.Services.AddSingleton<ISensorFeature, CurrentGameFeature>();
builder.Services.AddHostedService<MqttWorker>();
builder.Services.AddHostedService<StdinEventListener>();
builder.Services.AddSingleton<GameSystemCatalog>();
builder.Services.AddSingleton<DeviceState>();
builder.Services.AddSingleton<ISensorFeature, DeviceFeature>();
builder.Services.AddSingleton<DiscoveryPublisher>();
builder.Services.AddSingleton<DeviceIdentity>();
builder.Build().Run();
