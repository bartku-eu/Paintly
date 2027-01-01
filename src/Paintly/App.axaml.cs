using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Paintly.Services;
using Paintly.ViewModels;
using Paintly.Views;

namespace Paintly;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            InputDiagnostics.Start();
            desktop.Exit += (_, _) => InputDiagnostics.Shutdown();
            var store = new SettingsStore(SettingsStore.DefaultPath());
            var settings = store.Load(out bool recovered);
            ApplyTheme(settings.Theme);

            var window = new MainWindow();
            var viewModel = new MainViewModel(new DocumentDialogs(window), settings, SaveQuietly(store));
            viewModel.ThemeChanged += () => ApplyTheme(viewModel.Theme);
            window.DataContext = viewModel;
            if (recovered) viewModel.ShowStatus(Localizer.T("Ustawienia były uszkodzone. Przywrócono domyślne (kopia: settings.json.damaged)."));
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }

    public static void ApplyTheme(string theme) => Current!.RequestedThemeVariant = theme switch
    {
        "Light" => ThemeVariant.Light,
        "System" => ThemeVariant.Default,
        _ => ThemeVariant.Dark,
    };

    private static Action<AppSettings> SaveQuietly(SettingsStore store) => settings =>
    {
        try { store.Save(settings); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    };
}
