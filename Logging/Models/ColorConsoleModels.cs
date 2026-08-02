namespace Batocera2Mqtt.Logging.Models;

/// <summary>
/// Represents logging configuration for a particular log level.
/// </summary>
/// <param name="Prefix">Log level text.</param>
/// <param name="PrefixColor">Log level color.</param>
/// <param name="MessageColor">Log message color.</param>
public sealed record LogFormatConfig(string Prefix, string PrefixColor, string MessageColor);

/// <summary>
/// Color console formatter configuration.
/// </summary>
public sealed class ColorConsoleConfig
{
  /// <summary>Formatting configuration for log levels.</summary>
  private static readonly Dictionary<LogLevel, LogFormatConfig> LogLevelMap = new()
  {
    [LogLevel.Trace] = new LogFormatConfig("🫆 TRACE", AnsiColor.BrightBlue, AnsiColor.Dim),
    [LogLevel.Debug] = new LogFormatConfig(
      "🐞 DEBUG",
      AnsiColor.Magenta,
      AnsiColor.Combine(AnsiColor.Magenta, AnsiColor.Dim)
    ),
    [LogLevel.Information] = new LogFormatConfig(
      "ℹ INFO",
      AnsiColor.Blue,
      AnsiColor.Combine(AnsiColor.BrightBlue, AnsiColor.Dim)
    ),
    [LogLevel.Warning] = new LogFormatConfig("⚠️ WARN", AnsiColor.BrightYellow, AnsiColor.Yellow),
    [LogLevel.Error] = new LogFormatConfig(
      "‼️ ERROR",
      AnsiColor.Combine(AnsiColor.Dim, AnsiColor.Red),
      AnsiColor.Red
    ),
    [LogLevel.Critical] = new LogFormatConfig(
      "❌ CRITICAL",
      AnsiColor.Combine(AnsiColor.Bold, AnsiColor.BrightWhite, AnsiColor.BgRed),
      AnsiColor.Combine(AnsiColor.Dim, AnsiColor.Red)
    ),
  };

  /// <summary>Color for timestamp portion of log entry.</summary>
  public static readonly string TimestampColor = AnsiColor.Black;

  /// <summary>Color for category portion of log entry.</summary>
  public static readonly string CategoryColor = AnsiColor.Combine(
    AnsiColor.Underline,
    AnsiColor.White
  );

  /// <summary>Color for stack exception portion of log entry.</summary>
  public static readonly string ExceptionColor = AnsiColor.Combine(
    AnsiColor.BrightRed,
    AnsiColor.Dim
  );

  /// <summary>Color for "Stack Trace:" header above stack trace in log entry.</summary>
  public static readonly string StackTraceColor = AnsiColor.BrightRed;

  /// <summary>ANSI for resetting color.</summary>
  public static readonly string Reset = AnsiColor.Reset;

  /// <summary>
  /// Gets formatting configuration for specified log level.
  /// </summary>
  /// <param name="level">Log level.</param>
  public static LogFormatConfig GetConfig(LogLevel level) =>
    LogLevelMap.GetValueOrDefault(
      level,
      new LogFormatConfig("???", AnsiColor.Reset, AnsiColor.Reset)
    );
}
