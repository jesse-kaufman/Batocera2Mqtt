using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Daemon.Startup;
using Batocera2Mqtt.Features;
using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Logging;

var builder = Host.CreateApplicationBuilder(args);

// User-owned overrides, layered on top of the release-owned appsettings.json.
builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);

// The host registers these before the file above, so re-apply them to keep the
// documented precedence: command line > environment > appsettings.local.json.
builder.Configuration.AddEnvironmentVariables();
builder.Configuration.AddCommandLine(args);

builder
  .Services.AddSingleton(sp => new SystemCatalog(
    sp.GetRequiredService<AppOptions>().GameSystemsFile,
    sp.GetRequiredService<ILogger<SystemCatalog>>()
  ))
  .AddDaemon()
  .AddColorConsoleFormatter()
  .AddFeatures();

var host = builder.Build();

// Force options validation here so a misconfigured install reports what is
// missing, rather than surfacing as a stack trace from the hosting layer. Every
// section is checked so the user sees all the problems at once.
List<string> failures =
[
  .. StartupConfig.Validate<MqttOptions>(host.Services),
  .. StartupConfig.Validate<AppOptions>(host.Services),
  .. StartupConfig.Validate<DiscoveryOptions>(host.Services),
];

if (failures.Count > 0)
{
  StartupConfig.ReportInvalidConfiguration(failures);
  return 1;
}

host.Run();

return 0;
