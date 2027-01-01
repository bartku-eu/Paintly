using Avalonia;
using Avalonia.Win32;
using Paintly.Services;
namespace Paintly;
internal static class Program
{
    [STAThread] public static void Main(string[] args)
    {
        if (InputDiagnostics.Start())
            InputDiagnostics.Write($"rendererRequested={(OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("PAINTLY_DEFAULT_RENDERER") != "1" ? "AngleEgl+LowLatencyDxgiSwapChain" : "platformDefault")}");
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }
    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>().UsePlatformDetect();
        if (!OperatingSystem.IsWindows() || string.Equals(Environment.GetEnvironmentVariable("PAINTLY_DEFAULT_RENDERER"), "1", StringComparison.Ordinal))
            return builder.LogToTrace();
        return builder.With(new Win32PlatformOptions
        {
            RenderingMode = new[] { Win32RenderingMode.AngleEgl, Win32RenderingMode.Wgl, Win32RenderingMode.Software },
            CompositionMode = new[]
            {
                Win32CompositionMode.LowLatencyDxgiSwapChain,
                Win32CompositionMode.WinUIComposition,
                Win32CompositionMode.DirectComposition,
                Win32CompositionMode.RedirectionSurface
            }
        }).LogToTrace();
    }
}
