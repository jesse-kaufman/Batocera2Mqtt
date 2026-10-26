using Microsoft.Extensions.Logging.Console;

namespace Batocera2Mqtt.Logging;

public static class ColorConsoleSetup
{
  public static IServiceCollection AddColorConsoleFormatter(this IServiceCollection services) =>
    services
      .AddLogging(logging => logging.AddConsole(options => options.FormatterName = "colored"))
      .Configure<ConsoleFormatterOptions>(_ => { })
      .AddSingleton<ConsoleFormatter, ColorConsoleFormatter>();
}
