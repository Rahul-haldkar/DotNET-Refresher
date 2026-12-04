
using System;

namespace HighPerformanceLogParser;

public static class LogParser
{
    public static bool TryGetLogLevel(
        ReadOnlySpan<char> logLine,
        out ReadOnlySpan<char> logLevel)
    {
        logLevel = default;

        // Find the closing bracket of the timestamp.
        int closingBracket = logLine.IndexOf(']');

        if (closingBracket < 0)
            return false;

        // Text after the timestamp: " ERROR: Payment timeout."
        ReadOnlySpan<char> remaining = logLine[(closingBracket + 1)..];

        // Remove leading spaces without allocating.
        remaining = remaining.TrimStart();

        // Find the colon after the log level.
        int colonIndex = remaining.IndexOf(':');

        if (colonIndex <= 0)
            return false;

        // Slice the log level without creating a new string.
        logLevel = remaining[..colonIndex];

        return true;
    }
}

public class Program
{
    public static void Main()
    {
        string[] logLines =
        {
            "[2026-11-26T10:15:30Z] ERROR: Payment timeout.",
            "[2026-11-26T10:16:30Z] INFO: User logged in.",
            "[2026-11-26T10:17:30Z] WARNING: Disk space low.",
            "[2026-11-26T10:18:30Z] DEBUG: Request received."
        };

        foreach (string line in logLines)
        {
            if (LogParser.TryGetLogLevel(line.AsSpan(), out var level))
            {
                Console.WriteLine($"Log Level: {level.ToString()}");
            }
            else
            {
                Console.WriteLine("Invalid log format.");
            }
        }
    }
}
