using Avalonia.Controls;
using Paintly.ViewModels;

namespace Paintly.Views;

public partial class SettingsView : UserControl
{
    private bool selecting;

    public SettingsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => SelectCurrent();
        LanguageBox.SelectionChanged += (_, _) => { if (!selecting && DataContext is MainViewModel vm && LanguageBox.SelectedItem is ComboBoxItem { Tag: string lang }) vm.Language = lang; };
        ThemeBox.SelectionChanged += (_, _) => { if (!selecting && DataContext is MainViewModel vm && ThemeBox.SelectedItem is ComboBoxItem { Tag: string theme }) vm.Theme = theme; };
        LayoutBox.SelectionChanged += (_, _) => { if (!selecting && DataContext is MainViewModel vm && LayoutBox.SelectedItem is ComboBoxItem { Tag: string mode }) vm.LayoutMode = mode; };
    }

    private void SelectCurrent()
    {
        if (DataContext is not MainViewModel vm) return;
        selecting = true;
        try
        {
            LanguageBox.SelectedItem = LanguageBox.Items.OfType<ComboBoxItem>().First(item => (string?)item.Tag == vm.Language);
            ThemeBox.SelectedItem = ThemeBox.Items.OfType<ComboBoxItem>().First(item => (string?)item.Tag == vm.Theme);
            LayoutBox.SelectedItem = LayoutBox.Items.OfType<ComboBoxItem>().First(item => (string?)item.Tag == vm.LayoutMode);
        }
        finally { selecting = false; }
    }
}
