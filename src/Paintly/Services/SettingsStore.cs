using System.Text.Json;

namespace Paintly.Services;

/// <summary>Reads and writes settings atomically. A damaged file is kept aside and defaults are used.</summary>
public sealed class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string Path { get; } = path;

    public static string DefaultPath() =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Paintly", "settings.json");

    /// <summary>Returns settings and, when the file was unreadable, a warning key for the UI.</summary>
    public AppSettings Load(out bool recovered)
    {
        recovered = false;
        if (!File.Exists(Path)) return new AppSettings();
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Path)) ?? throw new JsonException("empty");
            return settings.Normalized();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            recovered = true;
            try { File.Copy(Path, Path + ".damaged", overwrite: true); } catch (IOException) { }
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var directory = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!;
        Directory.CreateDirectory(directory);
        var temporary = Path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings.Normalized(), Options));
        File.Move(temporary, Path, overwrite: true);
    }
}
