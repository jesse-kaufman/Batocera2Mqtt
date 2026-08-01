using Batocera2Mqtt.Common;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features;

var builder = Host.CreateApplicationBuilder(args);

builder
  .Services.AddSingleton(sp => new SystemCatalog(
    sp.GetRequiredService<AppOptions>().GameSystemsFile,
    sp.GetRequiredService<ILogger<SystemCatalog>>()
  ))
  .AddDaemon()
  .AddFeatures();

builder.Build().Run();
