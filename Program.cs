using Batocera2Mqtt.Common;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<SystemCatalog>().AddDaemon().AddFeatures();

builder.Build().Run();
