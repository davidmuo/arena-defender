using System;
using System.IO;
using System.Text;

namespace ArenaDefender.Core;

/// <summary>
/// Writes unhandled exceptions to a timestamped crash log next to the executable,
/// so a runtime failure leaves a diagnosable report instead of vanishing. The
/// logger is deliberately defensive: it never throws, because it runs on the error
/// path where a second failure must not mask the first.
/// </summary>
public static class CrashLogger
{
    /// <summary>Writes <paramref name="exception"/> to a crash log and returns the file path (or null on failure).</summary>
    public static string? Write(Exception exception)
    {
        try
        {
            string fileName = $"crash-{DateTime.Now:yyyyMMdd-HHmmss}.log";
            string path = Path.Combine(AppContext.BaseDirectory, fileName);

            var report = new StringBuilder();
            report.AppendLine("Arena Defender — crash report");
            report.AppendLine($"Timestamp : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"OS        : {Environment.OSVersion}");
            report.AppendLine($".NET      : {Environment.Version}");
            report.AppendLine(new string('-', 60));
            AppendException(report, exception);

            File.WriteAllText(path, report.ToString());
            Console.Error.WriteLine($"Arena Defender crashed. A report was written to: {path}");
            return path;
        }
        catch
        {
            // The logger must never throw on the failure path.
            return null;
        }
    }

    private static void AppendException(StringBuilder report, Exception exception, int depth = 0)
    {
        string indent = new(' ', depth * 2);
        report.AppendLine($"{indent}{exception.GetType().FullName}: {exception.Message}");
        report.AppendLine($"{indent}{exception.StackTrace}");
        if (exception.InnerException is not null)
        {
            report.AppendLine($"{indent}-- caused by --");
            AppendException(report, exception.InnerException, depth + 1);
        }
    }
}
