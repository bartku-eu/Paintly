using Avalonia.Input;
using Paintly.Services;
using Paintly.ViewModels;
using Paintly.Views;

static class Stage9Checks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }

    sealed class NoDialogs : Paintly.Services.IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string suggestedName) => Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync() => Task.FromResult(SaveDecision.Discard);
        public Task ShowErrorAsync(string message) => Task.CompletedTask;
    }

    static bool Key(MainViewModel vm, Key key, KeyModifiers modifiers = KeyModifiers.None) =>
        MainWindow.HandleShortcut(vm, new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers });

    public static void Run()
    {
        using (var vm = new MainViewModel(new NoDialogs()))
        {
            Check(Key(vm, Avalonia.Input.Key.E) && vm.SelectedTool.Name == "Gumka", "E selects the eraser");
            Check(Key(vm, Avalonia.Input.Key.B) && vm.SelectedTool.Name == "Pisak", "B selects the brush");
            Check(Key(vm, Avalonia.Input.Key.G) && vm.SelectedTool.Name == "Wiadro", "G selects the bucket");
            Check(Key(vm, Avalonia.Input.Key.T) && vm.SelectedTool.Name == "Tekst", "T selects the text tool");
            Check(Key(vm, Avalonia.Input.Key.W) && vm.SelectedTool.Name == "Różdżka", "W selects the magic wand");
            Check(Key(vm, Avalonia.Input.Key.OemCloseBrackets) == true, "] is handled");
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Pisak");
            double before = vm.BrushSize;
            Key(vm, Avalonia.Input.Key.OemCloseBrackets); Check(vm.BrushSize == before + 1, "] enlarges the brush by one pixel");
            Key(vm, Avalonia.Input.Key.OemOpenBrackets, KeyModifiers.Shift); Check(vm.BrushSize == before - 9, "Shift+[ shrinks the brush by ten pixels");
            double zoom = vm.Zoom;
            Key(vm, Avalonia.Input.Key.OemPlus, KeyModifiers.Control); Check(vm.Zoom > zoom, "Ctrl+plus zooms in");
            Check(!Key(vm, Avalonia.Input.Key.Z), "unbound letters are not consumed");
        }

        using (var vm = new MainViewModel(new NoDialogs()))
        {
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Pisak");
            vm.BrushSize = 40;
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Ołówek");
            Check(vm.BrushSize == 24, "each tool starts with its own remembered size");
            vm.BrushSize = 6;
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Pisak");
            Check(vm.BrushSize == 40, "switching back restores the brush size");
            vm.ResetTool();
            Check(vm.BrushSize == 24 && !vm.Settings.ToolPresets.ContainsKey("Pisak"), "restore defaults clears the tool's memory");
        }

        bool persisted = false;
        using (var vm = new MainViewModel(new NoDialogs(), new AppSettings(), _ => persisted = true))
        {
            vm.SelectedColor = Avalonia.Media.Brush.Parse("#112233");
            vm.SelectedColor = Avalonia.Media.Brush.Parse("#445566");
            Check(vm.RecentColors.Count >= 2 && vm.RecentColors[0] == "#445566" && vm.RecentColors[1] == "#112233",
                "recent colours put the latest colour first");
            for (int i = 0; i < 20; i++) vm.SelectedColor = Avalonia.Media.Brush.Parse($"#{i:X2}00{i:X2}");
            Check(vm.RecentColors.Count == AppSettings.MaxRecentColors, "recent colours are limited to twelve");
            Check(vm.RecentColors.Distinct().Count() == vm.RecentColors.Count, "recent colours contain no duplicates");

            vm.SetSecondaryHex("#00FF00");
            vm.SetPrimaryHex("#FF0000");
            vm.SwapColors();
            Check(vm.ColorHex == "#00FF00" && vm.SecondaryColorHex == "#FF0000", "swap exchanges primary and secondary colours");
            Check(!vm.CustomColors.Contains("#FF0000"), "custom palette starts empty");
            vm.SetPrimaryHex("#123456");
            vm.AddCustomColor(); vm.AddCustomColor();
            Check(vm.CustomColors.Count(c => c == "#123456") == 1, "custom palette does not add duplicates");
            for (int i = 0; i < 12; i++) { vm.SetPrimaryHex($"#{i + 1:X2}{i + 1:X2}{i + 1:X2}"); vm.AddCustomColor(); }
            Check(vm.CustomColors.Count == AppSettings.MaxCustomColors && AppSettings.MaxCustomColors == 8, "custom palette is limited to eight colours");
            vm.RemoveCustomColor("#123456");
            Check(!vm.CustomColors.Contains("#123456"), "custom colours can be removed");
            Check(vm.Palette.Length == 48 && vm.Palette.Distinct().Count() == 48 && vm.FooterPalette.Count == 12, "palette offers 48 colours while the footer shows 12 basic ones");
            Check(vm.FooterPalette.Take(8).Contains("#399CFF") && vm.FooterPalette.Take(8).Contains("#8A55E8") && vm.FooterPalette.Take(8).Contains("#5DD177"), "footer palette includes blue, purple and green basics");
            Check(vm.FooterRecentColors.Count == 6, "footer shows half of the recent colours");
            vm.CompactLayout = true;
            Check(vm.FooterPalette.Count == 8 && !vm.ShowFooterExtras, "compact footer shows fewer swatches and hides custom/recent groups");
            vm.CompactLayout = false;
            vm.AlphaMove = false; Check(!vm.AlphaMove, "alpha move option can be disabled");
            vm.AlphaMove = true;
            vm.SelectSpecial("gold"); Check(vm.Options.Special == "gold", "special gold paint style is applied to tool options");
            vm.SelectSpecial("rainbow"); Check(vm.Options.Special == "rainbow", "special rainbow paint style is applied to tool options");
            vm.SelectedColor = Avalonia.Media.Brush.Parse("#112233"); Check(vm.Options.Special is null, "choosing a solid colour clears the special style");
            Check(persisted, "colour changes are persisted through the settings callback");
        }

        var normalized = new AppSettings
        {
            SecondaryColor = "red",
            CustomPalette = Enumerable.Range(1, 12).Select(i => $"#{i * 16:X2}{i * 8:X2}{i * 4:X2}").Concat(new[] { "bogus" }).ToList(),
            RecentColors = Enumerable.Range(0, 30).Select(i => $"#{i:X6}").ToList(),
        }.Normalized();
        Check(normalized.SecondaryColor == "#FFFFFF" && normalized.CustomPalette.Count == AppSettings.MaxCustomColors && normalized.RecentColors.Count == AppSettings.MaxRecentColors,
            "invalid colours are dropped and lists are capped when settings load");
    }
}
