using System.Diagnostics;

namespace Batocera2Mqtt.Daemon;

/// <summary>
/// Checks whether an emulator is currently running via Batocera's
/// <c>batocera-es-swissknife</c> tool.
/// </summary>
/// <param name="logger">Logger instance.</param>
public sealed partial class EmulatorProcessCheck(ILogger<EmulatorProcessCheck> logger)
{
  /// <summary>
  /// Runs <c>batocera-es-swissknife --emupid</c> to check for a running emulator.
  /// The command exits non-zero, or prints "0", when nothing is running.
  /// </summary>
  /// <param name="stoppingToken">Cancellation token.</param>
  /// <returns>True if an emulator process is currently running.</returns>
  /// <exception cref="InvalidOperationException"></exception>
  public async Task<bool> IsEmulatorRunningAsync(CancellationToken stoppingToken)
  {
    try
    {
      using var process =
        Process.Start(
          new ProcessStartInfo("batocera-es-swissknife", ["--emupid"])
          {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
          }
        ) ?? throw new InvalidOperationException("Could not start batocera-es-swissknife");

      var stdout = await process.StandardOutput.ReadToEndAsync(stoppingToken);
      await process.WaitForExitAsync(stoppingToken);

      return process.ExitCode == 0 && stdout.Trim() != "0" && stdout.Trim().Length > 0;
    }
    catch (Exception ex)
    {
      LogCheckFailed(ex);
      return false;
    }
  }

  [LoggerMessage(
    Level = LogLevel.Warning,
    Message = "Could not check for a running emulator via batocera-es-swissknife"
  )]
  private partial void LogCheckFailed(Exception exception);
}
