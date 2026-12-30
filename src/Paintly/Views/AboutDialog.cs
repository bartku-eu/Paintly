using Avalonia.Controls;
using Paintly.Services;

namespace Paintly.Views;

public static class AboutDialog
{
    public static async Task ShowAsync(Window owner)
    {
        var dialog = new ChromeDialog(owner, Localizer.T("O programie"), new AboutView(), 760, 520);
        await dialog.ShowDialog(owner);
    }
}
