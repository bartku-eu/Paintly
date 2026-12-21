using System.Reflection;

namespace Paintly.Services;

/// <summary>Version and build information read from assembly metadata.</summary>
public static class AppInfo
{
    private static Assembly Assembly => typeof(AppInfo).Assembly;

    public static string Version =>
        (Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0").Split('+')[0];

    public static string Build =>
        File.GetLastWriteTime(Assembly.Location).ToString("yyyy-MM-dd");
}
