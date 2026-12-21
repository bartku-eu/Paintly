using Avalonia.Controls;
using Avalonia.Media.Imaging;
namespace Paintly.Services;
/// <summary>Loads the packaged brand assets from the <c>assets</c> folder beside the executable.</summary>
public static class RuntimeAssets
{
    private static string PathOf(string relative) =>
        Path.Combine(AppContext.BaseDirectory, "assets", relative.Replace('/', Path.DirectorySeparatorChar));
    public static Bitmap LoadLogo()
    {
        using var stream = File.OpenRead(PathOf("images/logo.png"));
        return new Bitmap(stream);
    }
    public static WindowIcon LoadWindowIcon()
    {
        using var stream = File.OpenRead(PathOf("icons/paintly.ico"));
        return new WindowIcon(stream);
    }
}
