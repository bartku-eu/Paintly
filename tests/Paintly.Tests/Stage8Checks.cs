using System.Text.RegularExpressions;
using Paintly.Services;
using Paintly.ViewModels;

static class Stage8Checks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }

    public static void Run()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Paintly-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "settings.json");
            var store = new SettingsStore(path);

            var defaults = store.Load(out bool recovered);
            Check(!recovered && defaults.Language == "pl" && defaults.Theme == "Dark" && defaults.UsePenPressure && defaults.PalmProtection && !defaults.DrawWithTouch,
                "missing settings file yields the current defaults");

            store.Save(new AppSettings { Language = "en", Theme = "System", DrawWithTouch = true, UsePenPressure = false });
            var loaded = store.Load(out recovered);
            Check(!recovered && loaded.Language == "en" && loaded.Theme == "System" && loaded.DrawWithTouch && !loaded.UsePenPressure,
                "settings survive a save and load round-trip");
            Check(!File.Exists(path + ".tmp"), "atomic save leaves no temporary file behind");

            File.WriteAllText(path, "{ this is not json");
            var damaged = store.Load(out recovered);
            Check(recovered && damaged.Language == "pl" && damaged.Theme == "Dark", "damaged settings file falls back to defaults");
            Check(File.Exists(path + ".damaged"), "damaged settings file is preserved for the owner");

            File.WriteAllText(path, "{\"Language\":\"de\",\"Theme\":\"Blue\"}");
            var normalized = store.Load(out recovered);
            Check(!recovered && normalized.Language == "pl" && normalized.Theme == "Dark", "unknown language and theme values are normalised");

            Localizer.SetLanguage("en");
            Check(Localizer.T("Nowy") == "New" && Localizer.Get("Zapisz").Value == "Save", "English text is returned when English is selected");
            Localizer.SetLanguage("pl");
            Check(Localizer.T("Nowy") == "Nowy" && Localizer.Get("Zapisz").Value == "Zapisz", "Polish is the default text");

            var missing = UntranslatedKeys();
            Check(missing.Count == 0, "every UI key has an English translation" + (missing.Count == 0 ? "" : ": " + string.Join(" | ", missing.Take(10))));

            bool persisted = false;
            AppSettings? saved = null;
            using (var vm = new MainViewModel(new Dialogs(), new AppSettings(), settings => { persisted = true; saved = settings; }))
            {
                vm.DrawWithTouch = true;
                Check(persisted && saved!.DrawWithTouch, "changing a touch setting persists through the settings callback");
            }

            using (var vm = new MainViewModel(new Dialogs()))
            {
                var expectations = new Dictionary<string, (bool Size, bool Opacity)>
                {
                    ["Pędzel"] = (true, true), ["Gumka"] = (true, true), ["Wiadro"] = (false, true), ["Pipeta"] = (false, false),
                    ["Tekst"] = (false, true), ["Figury"] = (true, true), ["Zaznaczanie"] = (false, false), ["Kadrowanie"] = (false, false),
                };
                foreach (var (name, expected) in expectations)
                {
                    vm.SelectedTool = vm.Tools.First(t => t.Name == name);
                    Check(vm.ShowsSize == expected.Size && vm.ShowsOpacity == expected.Opacity,
                        $"panel shows only the settings that affect {name}");
                }
            }
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    /// <summary>Scans XAML and C# sources for UI keys without an English translation.</summary>
    static List<string> UntranslatedKeys()
    {
        var root = Path.GetFullPath("src/Paintly");
        var keys = new HashSet<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*.axaml", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\{loc:L\s+(?:'([^']*)'|([^}]*))\}"))
                keys.Add((m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Trim());
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains(Path.Combine("obj", "")) || file.EndsWith("Localizer.cs", StringComparison.Ordinal)) continue;
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"Localizer\.(?:T|F|Get)\(""((?:[^""\\]|\\.)*)"""))
                keys.Add(Regex.Unescape(m.Groups[1].Value));
        }
        var english = Localizer.English;
        return keys.Where(key => !english.ContainsKey(key)).OrderBy(k => k).ToList();
    }

    sealed class Dialogs : Paintly.Services.IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string suggestedName) => Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync() => Task.FromResult(SaveDecision.Discard);
        public Task ShowErrorAsync(string message) => Task.CompletedTask;
    }
}
