using Batocera2Mqtt;
using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features;
using Batocera2Mqtt.Features.CurrentGame;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton<MqttConnection>();
builder.Services.AddSingleton<EventDispatcher>();
builder.Services.AddSingleton<ISensorFeature, CurrentGameFeature>();
builder.Services.AddHostedService<MqttWorker>();
builder.Services.AddHostedService<StdinEventListener>();
builder.Build().Run();
