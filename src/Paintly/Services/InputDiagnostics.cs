using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Paintly.Services;

/// <summary>
/// Opt-in input/render diagnostics for measuring stylus and mouse latency on real Windows hardware.
/// Disabled by default; enabled by an <c>input-diag.enabled</c> marker next to Paintly.exe or by
/// setting the <c>PAINTLY_INPUT_DIAG=1</c> environment variable.
/// </summary>
public static class InputDiagnostics
{
    private static readonly object gate = new();
    private static readonly StringBuilder buffer = new();
    private static readonly Stopwatch clock = Stopwatch.StartNew();
    private static Timer? flushTimer;
    private static string? path;

    public static bool Enabled { get; private set; }
    public static string? LogPath => path;

    public static bool Start()
    {
        if (Enabled) return true;
        var baseDir = AppContext.BaseDirectory;
        var env = string.Equals(Environment.GetEnvironmentVariable("PAINTLY_INPUT_DIAG"), "1", StringComparison.Ordinal);
        var marker = File.Exists(Path.Combine(baseDir, "input-diag.enabled"));
        if (!env && !marker) return false;

        string dir;
        try
        {
            dir = Path.Combine(baseDir, "diagnostics");
            Directory.CreateDirectory(dir);
            var probe = Path.Combine(dir, ".write-test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
        }
        catch
        {
            try
            {
                dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Paintly", "diagnostics");
                Directory.CreateDirectory(dir);
            }
            catch { return false; }
        }

        path = Path.Combine(dir, "input-diag.log");
        try { File.WriteAllText(path, ""); }
        catch { path = null; return false; }

        Enabled = true;
        Write("===== Paintly input diagnostics =====");
        Write($"started={DateTime.Now:O} build={AppInfo.Phase} {AppInfo.BuildId}");
        Write($"os={RuntimeInformation.OSDescription} arch={RuntimeInformation.ProcessArchitecture}");
        Write($"runtime={RuntimeInformation.FrameworkDescription} processorCount={Environment.ProcessorCount}");
        Write($"baseDir={baseDir}");
        Write($"log={path}");
        Write("format: rel_ms event fields; all times in milliseconds, distances in document/screen pixels");
        flushTimer = new Timer(_ => Flush(), null, 250, 250);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Shutdown();
        return true;
    }

    public static double NowMs => clock.Elapsed.TotalMilliseconds;

    public static double ElapsedMs(long sinceTimestamp) =>
        sinceTimestamp == 0 ? 0 : Stopwatch.GetElapsedTime(sinceTimestamp).TotalMilliseconds;

    public static double BetweenMs(long startTimestamp, long endTimestamp) =>
        startTimestamp == 0 || endTimestamp == 0 ? 0 : Stopwatch.GetElapsedTime(startTimestamp, endTimestamp).TotalMilliseconds;

    public static void Write(string line)
    {
        if (!Enabled) return;
        var shouldFlush = false;
        lock (gate)
        {
            buffer.Append(clock.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture))
                .Append(' ').AppendLine(line);
            shouldFlush = buffer.Length >= 64 * 1024;
        }
        if (shouldFlush) Flush();
    }

    public static void Flush()
    {
        if (!Enabled || string.IsNullOrEmpty(path)) return;
        string? chunk;
        lock (gate)
        {
            if (buffer.Length == 0) return;
            chunk = buffer.ToString();
            buffer.Clear();
        }
        try { File.AppendAllText(path!, chunk); }
        catch { /* diagnostics must never break drawing */ }
    }

    public static void Shutdown()
    {
        if (!Enabled) return;
        flushTimer?.Dispose();
        flushTimer = null;
        Flush();
        Enabled = false;
    }

    public static string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    public static string S(SkiaSharp.SKPoint p) =>
        $"{p.X.ToString("0.##", CultureInfo.InvariantCulture)},{p.Y.ToString("0.##", CultureInfo.InvariantCulture)}";
}
