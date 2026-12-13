using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace DotNetNote.Diagnostics;

// Development-only startup diagnostics. No SQL, credentials or request payloads are recorded.
internal static class StartupPerformance
{
    private static readonly object Sync = new();
    private static Stopwatch? _startupClock;
    private static string? _logFile;
    private static bool _enabled;

    internal static bool Enabled => _enabled;

    internal static void Initialize(bool enabled, Stopwatch startupClock)
    {
        _enabled = enabled;
        _startupClock = startupClock;
        if (!enabled) return;

        try
        {
            var directory = Path.Combine(Path.GetTempPath(), "DotNetNote");
            Directory.CreateDirectory(directory);
            _logFile = Path.Combine(directory,
                $"startup-performance-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Environment.ProcessId}.log");
        }
        catch (Exception)
        {
            // Diagnostics must not prevent startup if the temporary directory is unavailable.
        }

        Mark("Startup diagnostics enabled");
        if (_logFile is not null) Write($"Log file: {_logFile}");
    }

    internal static void Mark(string name)
    {
        if (!_enabled || _startupClock is null) return;
        Write($"[Startup] +{_startupClock.ElapsedMilliseconds,7} ms | {name}");
    }

    internal static IDisposable Measure(string name) =>
        _enabled ? new Measurement(name) : NoOp.Instance;

    private static void Write(string message)
    {
        // Independent of Serilog/SQL so it also works before the host is built.
        lock (Sync)
        {
            try { Console.WriteLine(message); } catch (Exception) { }
            try { Debug.WriteLine(message); } catch (Exception) { }
            try
            {
                if (_logFile is not null)
                    File.AppendAllText(_logFile, message + Environment.NewLine);
            }
            catch (Exception) { }
        }
    }

    private sealed class Measurement : IDisposable
    {
        private readonly string _name;
        private readonly Stopwatch _clock;
        private int _disposed;

        internal Measurement(string name)
        {
            _name = name;
            Mark($"BEGIN {name}");
            _clock = Stopwatch.StartNew();
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            _clock.Stop();
            Mark($"END   {_name} | elapsed={_clock.ElapsedMilliseconds} ms");
        }
    }

    private sealed class NoOp : IDisposable
    {
        internal static readonly NoOp Instance = new();
        public void Dispose() { }
    }
}
