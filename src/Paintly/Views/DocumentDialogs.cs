using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Paintly.Drawing;
using Paintly.Services;
namespace Paintly.Views;
public sealed class DocumentDialogs(Window owner) : IDocumentDialogs, IDisposable
{
    private Bitmap? clipboardBitmap;
    public void Dispose() { clipboardBitmap?.Dispose(); clipboardBitmap=null; }
    private Window Create(string title, Control content, double height = 220) => new ChromeDialog(owner,title,new ScrollViewer { Content=content,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled },440,height);
    private static StackPanel Panel() => new() { Margin = new Thickness(24), Spacing = 14 };
    private static StackPanel Actions() => new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
    public async Task<NewDocumentOptions?> NewDocumentAsync()
    {
        var panel = Panel();
        var width = new NumericUpDown { Minimum = 1, Maximum = 16384, Value = 1920, Increment = 1, FormatString = "0" };
        var height = new NumericUpDown { Minimum = 1, Maximum = 16384, Value = 1280, Increment = 1, FormatString = "0" };
        var transparent = new CheckBox { Content = Localizer.T("Przezroczyste tło (domyślnie białe)") };
        var error = new TextBlock { Foreground = Avalonia.Media.Brushes.Salmon, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        panel.Children.Add(new TextBlock { Text = Localizer.T("Wymiary obrazu w pikselach"), FontSize = 18 });
        panel.Children.Add(new TextBlock { Text = Localizer.T("Szerokość") }); panel.Children.Add(width);
        panel.Children.Add(new TextBlock { Text = Localizer.T("Wysokość") }); panel.Children.Add(height);
        panel.Children.Add(transparent); panel.Children.Add(error);
        var buttons = Actions(); var cancel = new Button { Content = "Anuluj" }; var create = new IconButton { Label = Localizer.T("Utwórz"), Glyph="M12,3 L12,21 M3,12 L21,12",Classes={"primary"} };
        buttons.Children.Add(cancel); buttons.Children.Add(create); panel.Children.Add(buttons);
        var dialog = Create(Localizer.T("Nowy dokument"), panel, 450);
        cancel.Click += (_, _) => dialog.Close();
        create.Click += (_, _) =>
        {
            try
            {
                if (width.Value is null || height.Value is null || width.Value != decimal.Truncate(width.Value.Value) || height.Value != decimal.Truncate(height.Value.Value))
                    throw new ArgumentException(Localizer.T("Podaj całkowite wymiary obrazu."));
                var w = (int)width.Value; var h = (int)height.Value;
                RasterDocument.ValidateSize(w, h);
                dialog.Close(new NewDocumentOptions(w, h, transparent.IsChecked == true));
            }
            catch (ArgumentException e) { error.Text = e.Message; }
        };
        return await dialog.ShowDialog<NewDocumentOptions?>(owner);
    }
    public async Task<string?> OpenPathAsync()
    {
        var result = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Localizer.T("Otwórz obraz"), AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Obrazy") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp"] }]
        });
        return result.Count == 0 ? null : result[0].TryGetLocalPath() ?? throw new IOException(Localizer.T("Wybierz plik na lokalnym dysku."));
    }
    public async Task<string?> SavePathAsync(string suggestedName)
    {
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Localizer.T("Zapisz obraz"), SuggestedFileName = suggestedName, DefaultExtension = "png",
            FileTypeChoices = [new FilePickerFileType(Localizer.T("PNG — przezroczystość")) { Patterns = ["*.png"] },new FilePickerFileType(Localizer.T("JPEG — białe tło")) { Patterns = ["*.jpg","*.jpeg"] },new FilePickerFileType(Localizer.T("BMP — białe tło")) { Patterns = ["*.bmp"] },new FilePickerFileType("WebP") { Patterns = ["*.webp"] }], ShowOverwritePrompt = true
        });
        return file is null ? null : file.TryGetLocalPath() ?? throw new IOException(Localizer.T("Wybierz lokalny dysk do zapisu."));
    }
    public async Task<NewDocumentOptions?> ResizeAsync(int width,int height)
    {
        var panel=Panel();
        var w=new NumericUpDown { Minimum=1,Maximum=16384,Value=width,FormatString="0" };
        var h=new NumericUpDown { Minimum=1,Maximum=16384,Value=height,FormatString="0" };
        var aspect=new CheckBox { Content=Localizer.T("Zachowaj proporcje"),IsChecked=true };
        bool updating=false;
        w.ValueChanged+=(_,_)=>{ if(updating || aspect.IsChecked!=true || w.Value is null) return; updating=true; h.Value=Math.Clamp(decimal.Round(w.Value.Value*height/width),1,16384); updating=false; };
        h.ValueChanged+=(_,_)=>{ if(updating || aspect.IsChecked!=true || h.Value is null) return; updating=true; w.Value=Math.Clamp(decimal.Round(h.Value.Value*width/height),1,16384); updating=false; };
        panel.Children.Add(new TextBlock { Text=Localizer.T("Skalowanie obrazu z interpolacją"),FontSize=18 });
        panel.Children.Add(new TextBlock { Text=Localizer.T("Szerokość (px)") }); panel.Children.Add(w);
        panel.Children.Add(new TextBlock { Text=Localizer.T("Wysokość (px)") }); panel.Children.Add(h); panel.Children.Add(aspect);
        var error=new TextBlock { Foreground=Avalonia.Media.Brushes.Salmon,TextWrapping=Avalonia.Media.TextWrapping.Wrap }; panel.Children.Add(error);
        var actions=Actions(); var cancel=new Button { Content="Anuluj" }; var apply=new IconButton { Label="Skaluj",Glyph="M3,9 L3,3 9,3 M15,3 L21,3 21,9 M21,15 L21,21 15,21 M9,21 L3,21 3,15",Classes={"primary"} }; actions.Children.Add(cancel); actions.Children.Add(apply); panel.Children.Add(actions);
        var dialog=Create(Localizer.T("Rozmiar obrazu"),panel,470);
        cancel.Click+=(_,_)=>dialog.Close();
        apply.Click+=(_,_)=>{ try { if(w.Value is null || h.Value is null || w.Value!=decimal.Truncate(w.Value.Value) || h.Value!=decimal.Truncate(h.Value.Value)) throw new ArgumentException(Localizer.T("Podaj całkowite wymiary.")); int dw=(int)w.Value.Value,dh=(int)h.Value.Value; RasterDocument.ValidateSize(dw,dh); dialog.Close(new NewDocumentOptions(dw,dh,false)); } catch(ArgumentException e) { error.Text=e.Message; } };
        return await dialog.ShowDialog<NewDocumentOptions?>(owner);
    }
    public async Task SetClipboardImageAsync(byte[] png)
    {
        var clipboard=owner.Clipboard??throw new NotSupportedException(Localizer.T("Schowek jest niedostępny."));
        var bitmap=await Task.Run(()=> { using var stream=new MemoryStream(png); return new Bitmap(stream); });
        try { await clipboard.SetBitmapAsync(bitmap); await clipboard.FlushAsync(); clipboardBitmap?.Dispose(); clipboardBitmap=bitmap; }
        catch { bitmap.Dispose(); throw; }
        // Avalonia owns the clipboard transfer and its bitmap until the data is replaced.
    }
    public async Task<byte[]?> GetClipboardImageAsync()
    {
        var clipboard=owner.Clipboard??throw new NotSupportedException(Localizer.T("Schowek jest niedostępny."));
        using var bitmap=await clipboard.TryGetBitmapAsync();
        if(bitmap is null) return null;
        RasterDocument.ValidateSize(bitmap.PixelSize.Width,bitmap.PixelSize.Height);
        return await Task.Run(()=> { using var stream=new MemoryStream(); bitmap.Save(stream,new PngBitmapEncoderOptions()); return stream.ToArray(); });
    }
    public async Task<SaveDecision> ConfirmChangesAsync()
    {
        var panel = Panel();
        panel.Margin = new Thickness(24, 24, 24, 16);
        panel.Children.Add(new TextBlock { Text = Localizer.T("Zapisać zmiany w obrazie?"), FontSize = 20 });
        panel.Children.Add(new TextBlock { Text = Localizer.T("Niezapisane zmiany zostaną utracone."), TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var actions = Actions(); panel.Children.Add(actions);
        var dialog = Create(Localizer.T("Niezapisane zmiany"), panel, 206);
        foreach (var (label, decision) in new[] { ("Anuluj", SaveDecision.Cancel), (Localizer.T("Nie zapisuj"), SaveDecision.Discard), ("Zapisz", SaveDecision.Save) })
        {
            Button button=decision==SaveDecision.Save ? new IconButton { Label=label,Glyph="M4,3 L18,3 21,6 21,21 3,21 3,3 Z M7,3 L7,10 17,10 17,3 M7,21 L7,14 17,14 17,21",Classes={"primary"} } : new Button { Content=label };
            button.Click += (_, _) => dialog.Close(decision); actions.Children.Add(button);
        }
        return await dialog.ShowDialog<SaveDecision>(owner);
    }
    public async Task ShowErrorAsync(string message)
    {
        var panel = Panel();
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var close = new Button { Content = "Zamknij", HorizontalAlignment = HorizontalAlignment.Right }; panel.Children.Add(close);
        var dialog = Create(Localizer.T("Nie udało się wykonać operacji"), panel, 260);
        close.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(owner);
    }
}






