using Microsoft.Extensions.Options;

namespace Batocera2Mqtt.Daemon.Startup;

/// <summary>
/// Startup-time diagnostics shown before logging is available.
/// </summary>
public static class StartupConfigCheck
{
  /// <summary>
  /// Resolves an options section, returning its validation failures rather than
  /// throwing, so every section can be checked before reporting.
  /// </summary>
  /// <typeparam name="TOptions">Options section to validate.</typeparam>
  /// <param name="services">Service provider to resolve from.</param>
  /// <returns>Validation failures, empty when the section is valid.</returns>
  public static IEnumerable<string> Validate<TOptions>(IServiceProvider services)
    where TOptions : class
  {
    try
    {
      services.GetRequiredService<TOptions>();
      return [];
    }
    catch (OptionsValidationException ex)
    {
      return ex.Failures;
    }
  }

  /// <summary>
  /// Prints an actionable message when required settings are missing, instead of
  /// letting an options validation exception surface as a stack trace.
  /// </summary>
  /// <param name="failures">Validation failures across all options sections.</param>
  public static void ReportInvalidConfiguration(IReadOnlyCollection<string> failures)
  {
    var configFile = Path.Combine(AppContext.BaseDirectory, "appsettings.local.json");

    Console.Error.WriteLine();
    Console.Error.WriteLine("batocera2mqtt is not configured yet.");
    Console.Error.WriteLine();

    foreach (var failure in failures)
      Console.Error.WriteLine($"  - {failure}");

    Console.Error.WriteLine();
    Console.Error.WriteLine("Set the missing values in:");
    Console.Error.WriteLine($"  {configFile}");
    Console.Error.WriteLine();
    Console.Error.WriteLine("For example:");
    Console.Error.WriteLine(
      """
        {
          "Mqtt": {
            "Host": "mqtt.example.org",
            "Username": "batocera",
            "Password": "your-password",
            "ClientId": "batocera2mqtt-living-room"
          },
          "Discovery": {
            "DeviceId": "living_room"
          }
        }
      """
    );
    Console.Error.WriteLine("ClientId and DeviceId must be unique per device — running install.sh");
    Console.Error.WriteLine("generates both from the hostname.");
    Console.Error.WriteLine();
    Console.Error.WriteLine(
      "Any setting from appsettings.json can be overridden there, or set as an"
    );
    Console.Error.WriteLine(
      "environment variable (Mqtt__Password=...). Do not edit appsettings.json"
    );
    Console.Error.WriteLine("directly — it is replaced on upgrade.");
    Console.Error.WriteLine();
  }
}
