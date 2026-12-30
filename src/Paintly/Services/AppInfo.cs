using System.Reflection;

namespace Paintly.Services;

/// <summary>Build identity from assembly metadata (phase and YYMMDDNNN Build ID before RTM).</summary>
public static class AppInfo
{
    private static Assembly Assembly => typeof(AppInfo).Assembly;
    private static string Metadata(string key) =>
        Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == key)?.Value ?? "";

    public static string Phase => string.IsNullOrWhiteSpace(Metadata("Phase")) ? "RC" : Metadata("Phase");
    public static string BuildId => string.IsNullOrWhiteSpace(Metadata("BuildId")) ? "dev" : Metadata("BuildId");
    public static string Version =>
        (Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "RC Build dev").Split('+')[0];
    public static string Build =>
        File.GetLastWriteTime(Assembly.Location).ToString("yyyy-MM-dd");
}
