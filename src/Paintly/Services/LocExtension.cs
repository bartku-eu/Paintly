using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace Paintly.Services;

/// <summary>XAML markup: <c>Text="{loc:L Nowy}"</c>. The key is the Polish source text; quote keys that contain commas.</summary>
public sealed class LExtension(string key) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding(nameof(LocText.Value)) { Source = Localizer.Get(key), Mode = BindingMode.OneWay };
}
