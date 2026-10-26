using System.Diagnostics;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Daemon.Commands;

/// <summary>
/// Runs the shell command configured for an incoming Home Assistant command.
/// </summary>
/// <param name="options">Configured commands, keyed by command name.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class CommandRunner(CommandOptions options, ILogger<CommandRunner> logger)
{
  /// <summary>
  /// Runs the command configured for the given type, if one is set.
  /// </summary>
  /// <param name="command">Command to run.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  /// <exception cref="InvalidOperationException">If unable to run command.</exception>
  public async Task RunAsync(BatoceraCommand command, CancellationToken stoppingToken)
  {
    var commandLine = command switch
    {
      BatoceraCommand.Shutdown => options.Shutdown,
      BatoceraCommand.Reboot => options.Reboot,
      BatoceraCommand.Quit => options.Quit,
      _ => "",
    };

    if (string.IsNullOrWhiteSpace(commandLine))
    {
      LogNotConfigured(command);
      return;
    }

    LogRunning(command, commandLine);

    try
    {
      using var process =
        Process.Start(
          new ProcessStartInfo("/bin/sh", ["-c", commandLine])
          {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
          }
        ) ?? throw new InvalidOperationException($"Could not start: {commandLine}");

      var stdout = await process.StandardOutput.ReadToEndAsync(stoppingToken);
      var stderr = await process.StandardError.ReadToEndAsync(stoppingToken);
      await process.WaitForExitAsync(stoppingToken);

      if (process.ExitCode != 0)
        LogFailed(command, process.ExitCode, stderr.Trim());
      else if (!string.IsNullOrWhiteSpace(stdout))
        LogOutput(command, stdout);
    }
    catch (Exception ex)
    {
      LogStartFailed(ex, command, commandLine);
    }
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Running {Command}: {CommandLine}")]
  private partial void LogRunning(BatoceraCommand command, string commandLine);

  [LoggerMessage(Level = LogLevel.Information, Message = "{Command} output: {Output}")]
  private partial void LogOutput(BatoceraCommand command, string output);

  [LoggerMessage(Level = LogLevel.Warning, Message = "No command configured for {Command}")]
  private partial void LogNotConfigured(BatoceraCommand command);

  [LoggerMessage(Level = LogLevel.Error, Message = "{Command} exited with {ExitCode}: {Error}")]
  private partial void LogFailed(BatoceraCommand command, int exitCode, string error);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not run {Command}: {CommandLine}")]
  private partial void LogStartFailed(
    Exception exception,
    BatoceraCommand command,
    string commandLine
  );
}
