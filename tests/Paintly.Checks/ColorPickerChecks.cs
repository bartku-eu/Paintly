using Avalonia.Media;
using Paintly.Models;
using SkiaSharp;

static class ColorPickerChecks
{
    static void Check(bool ok,string label) { if(!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }

    public static void Run()
    {
        var cases = new[]
        {
            (Colors.Red, "red"), (Colors.Lime, "lime"), (Colors.Blue, "blue"),
            (Colors.White, "white"), (Colors.Black, "black"), (Color.FromRgb(57,156,255), "brand blue"),
            (Color.FromRgb(0x83,0x1B,0x43), "deep magenta")
        };
        foreach (var (color, name) in cases)
        {
            var (h, s, v) = ColorMath.ToHsv(color);
            var roundTrip = ColorMath.FromHsv(h, s, v);
            Check(roundTrip.R == color.R && roundTrip.G == color.G && roundTrip.B == color.B,
                $"HSV round-trip preserves {name}");
        }
        Check(ColorMath.FromHsv(-30, 1, 1) == ColorMath.FromHsv(330, 1, 1), "negative hue wraps");
        Check(ColorMath.FromHsv(390, 1, 1) == ColorMath.FromHsv(30, 1, 1), "hue above 360 wraps");
        Check(ColorMath.FromHsv(200, 2, -1) == Colors.Black, "saturation and value clamp to a valid colour");
        Check(ColorMath.ToHsv(Colors.Red).Saturation == 1 && ColorMath.ToHsv(Colors.White).Saturation == 0,
            "greys have zero saturation");

        Check(ColorMath.TryParseHex("#399CFF", out var parsed) && parsed == Color.FromRgb(57,156,255),
            "HEX parser accepts the palette format");
        foreach (var invalid in new[] { null, "", "399CFF", "#399CF", "#399CFFF", "#GGGGGG", " #399C" })
            Check(!ColorMath.TryParseHex(invalid, out _), $"HEX parser rejects \"{invalid}\"");
        Check(ColorMath.ToHex(Color.FromRgb(57,156,255)) == "#399CFF", "HEX formatter round-trips");

        using var vm = new Paintly.ViewModels.MainViewModel(new Dialogs());
        Check(vm.Palette.Length >= 24 && vm.Palette.Distinct().Count() == vm.Palette.Length,
            $"palette offers {vm.Palette.Length} unique colours");
        Check(vm.Palette.All(hex => ColorMath.TryParseHex(hex, out _)), "every palette entry is a valid HEX colour");
    }

    sealed class Dialogs : Paintly.Services.IDocumentDialogs
    {
        public Task<Paintly.Services.NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<Paintly.Services.NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name) => Task.FromResult<string?>(null);
        public Task<Paintly.Services.SaveDecision> ConfirmChangesAsync() => Task.FromResult(Paintly.Services.SaveDecision.Cancel);
        public Task ShowErrorAsync(string message) => Task.CompletedTask;
    }
}
