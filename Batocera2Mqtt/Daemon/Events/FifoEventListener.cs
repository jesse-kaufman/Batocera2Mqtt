using System.Diagnostics;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Daemon.Events;

/// <summary>
/// Reads Batocera events from a named pipe (FIFO) and dispatches them.
/// Each event script invocation opens the pipe, writes one line, and closes it.
/// </summary>
/// <param name="dispatcher">Dispatcher for incoming events.</param>
/// <param name="options">App options with path to the event pipe.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class FifoEventListener(
  EventDispatcher dispatcher,
  AppOptions options,
  ILogger<FifoEventListener> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    var path = options.EventPipe;

    if (!await TryCreatePipeAsync(path, stoppingToken))
      return;

    LogListening(path);

    // Opening and reading a FIFO are blocking syscalls that ignore the cancellation
    // token, so shutdown would stall until the host's timeout expired. Writing a
    // byte to our own pipe releases whichever call is blocked and lets the loop see
    // that cancellation was requested.
    await using var wakeOnShutdown = stoppingToken.Register(() =>
    {
      try
      {
        using var wake = new FileStream(path, FileMode.Open, FileAccess.Write);
        wake.WriteByte((byte)'\n');
        wake.Flush();
      }
      catch (IOException)
      {
        // The reader already exited and closed its end — nothing left to wake.
      }
      catch (Exception ex)
      {
        LogWakeFailed(ex, path);
      }
    });

    while (!stoppingToken.IsCancellationRequested)
    {
      try
      {
        // Opening blocks until a writer connects; the read loop ends at EOF when
        // the last writer closes, so the pipe is reopened for the next event.
        using var reader = new StreamReader(
          new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
        );

        while (
          !stoppingToken.IsCancellationRequested
          && await reader.ReadLineAsync(stoppingToken) is { } line
        )
        {
          if (string.IsNullOrWhiteSpace(line))
            continue;

          var parts = line.Split(
            '|',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
          );

          if (parts.Length == 0)
            continue;

          var args = Array.ConvertAll(parts[1..], UnescapeShellBackslashes);
          await dispatcher.DispatchAsync(parts[0], args, stoppingToken);
        }
      }
      catch (OperationCanceledException)
      {
        return;
      }
      catch (Exception ex)
      {
        LogReadFailed(ex, path);
        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
      }
    }
  }

  /// <summary>
  /// Removes shell-style backslash escaping. EmulationStation passes event
  /// arguments (e.g. ROM paths) pre-escaped as if for a shell command line, so a
  /// path like <c>Foo (Bar).squashfs</c> arrives as <c>Foo\ \(Bar\).squashfs</c>.
  /// </summary>
  /// <param name="value">Raw argument as received from the event pipe.</param>
  /// <returns>The argument with escaping backslashes removed.</returns>
  private static string UnescapeShellBackslashes(string value)
  {
    if (!value.Contains('\\', StringComparison.Ordinal))
      return value;

    var result = new System.Text.StringBuilder(value.Length);
    for (var i = 0; i < value.Length; i++)
    {
      if (value[i] == '\\' && i + 1 < value.Length)
        i++;

      result.Append(value[i]);
    }

    return result.ToString();
  }

  /// <summary>
  /// Creates the FIFO via mkfifo if it does not already exist.
  /// </summary>
  /// <param name="path">Path to the FIFO.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>True if the FIFO exists and is usable.</returns>
  private async Task<bool> TryCreatePipeAsync(string path, CancellationToken ct)
  {
    if (File.Exists(path))
      return true;

    try
    {
      Directory.CreateDirectory(Path.GetDirectoryName(path)!);

      using var mkfifo = Process.Start(
        new ProcessStartInfo("mkfifo", [path]) { RedirectStandardError = true }
      );

      if (mkfifo is null)
      {
        LogCreateFailed(null, path);
        return false;
      }

      await mkfifo.WaitForExitAsync(ct);

      if (mkfifo.ExitCode != 0)
      {
        LogCreateFailed(null, path);
        return false;
      }

      return true;
    }
    catch (Exception ex)
    {
      LogCreateFailed(ex, path);
      return false;
    }
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Listening for events on {Path}")]
  private partial void LogListening(string path);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not create event pipe at {Path}")]
  private partial void LogCreateFailed(Exception? exception, string path);

  [LoggerMessage(Level = LogLevel.Error, Message = "Error reading event pipe at {Path}")]
  private partial void LogReadFailed(Exception? exception, string path);

  [LoggerMessage(
    Level = LogLevel.Debug,
    Message = "Could not signal event pipe at {Path} during shutdown"
  )]
  private partial void LogWakeFailed(Exception? exception, string path);
}
