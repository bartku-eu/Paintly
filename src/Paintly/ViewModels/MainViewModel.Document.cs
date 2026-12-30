using Paintly.Drawing;
using Paintly.Services;
using SkiaSharp;
namespace Paintly.ViewModels;
public sealed partial class MainViewModel : IDisposable
{
    private readonly IDocumentDialogs dialogs;
    private readonly ImageFileService files = new();
    private RasterDocument engine = new(1920, 1280, SKColors.White);
    private string? path;
    private bool dirty, busy;
    private string status = Localizer.T("Pisak · przeciągnij po płótnie, aby rysować");
    public RasterDocument Engine => engine;
    public bool IsBusy => busy;
    public bool IsDirty => dirty;
    public string DocumentName => path is null ? Localizer.T("Bez tytułu") : Path.GetFileName(path);
    public string DocumentTitle => DocumentName + (dirty ? " •" : "");
    public string Status => status;
    public AsyncCommand NewCommand { get; }
    public AsyncCommand OpenCommand { get; }
    public AsyncCommand SaveCommand { get; }
    public AsyncCommand SaveAsCommand { get; }
    public MainViewModel(IDocumentDialogs dialogs, AppSettings? settings = null, Action<AppSettings>? persist = null)
    {
        this.dialogs = dialogs;
        Settings = settings ?? new AppSettings();
        persistSettings = persist;
        Localizer.SetLanguage(Settings.Language);
        NewCommand = new(() => PerformAsync(NewAsync), () => !busy);
        OpenCommand = new(() => PerformAsync(OpenAsync), () => !busy);
        SaveCommand = new(() => PerformAsync(async () => { await SaveCoreAsync(false); }), () => !busy);
        SaveAsCommand = new(() => PerformAsync(async () => { await SaveCoreAsync(true); }), () => !busy);
        InitializeEditing();
    }
    private void SetBusy(bool value,bool transient=false)
    {
        busy = value; if(transient) return; Changed(nameof(IsBusy));
        NewCommand.Refresh(); OpenCommand.Refresh(); SaveCommand.Refresh(); SaveAsCommand.Refresh(); RefreshCommands();
    }
    private void SetStatus(string value) { status = value; Changed(nameof(Status)); }
    public void ShowStatus(string value) => SetStatus(value);
    public void StrokeCommitted() { dirty = true; Changed(nameof(IsDirty)); Changed(nameof(DocumentName)); Changed(nameof(DocumentTitle)); }
    private async Task PerformAsync(Func<Task> action)
    {
        if (busy) return;
        CancelInteraction?.Invoke();
        engine.Cancel();
        SetBusy(true);
        try { await action(); }
        catch (Exception e)
        {
            SetStatus(Localizer.T("Operacja nie powiodła się. Dokument pozostał otwarty."));
            await dialogs.ShowErrorAsync(e is OutOfMemoryException ? Localizer.T("Brakuje pamięci. Wybierz mniejszy obraz.") : e.Message);
        }
        finally { SetBusy(false); }
    }
    private void Replace(RasterDocument next, string? filePath)
    {
        var previous = engine;
        engine = next; path = filePath; dirty = false; savedRevision=next.Revision; Selection=null;
        Changed(nameof(Engine)); Changed(nameof(Document)); Changed(nameof(CanvasWidth)); Changed(nameof(CanvasHeight));
        Changed(nameof(DocumentName)); Changed(nameof(DocumentTitle)); Changed(nameof(IsDirty));
        previous.Dispose(); RefreshCommands(); VisualChanged?.Invoke();
    }
    private async Task NewAsync()
    {
        var options = await dialogs.NewDocumentAsync();
        if (options is null || !await CanDiscardAsync()) return;
        SetStatus("Tworzenie dokumentu…");
        var next = await Task.Run(() => new RasterDocument(options.Width, options.Height, options.Transparent ? SKColors.Transparent : SKColors.White));
        Replace(next, null);
        SetStatus("Nowy dokument · gotowy do rysowania");
    }
    private async Task OpenAsync()
    {
        var selectedPath = await dialogs.OpenPathAsync();
        if (selectedPath is null || !await CanDiscardAsync()) return;
        SetStatus("Otwieranie obrazu…");
        var next = await Task.Run(() => files.Open(selectedPath));
        Replace(next, selectedPath);
        SetStatus("Otwarto obraz");
    }
    private async Task<bool> SaveCoreAsync(bool saveAs)
    {
        var target = path;
        if (saveAs || target is null)
            target = await dialogs.SavePathAsync(Path.GetFileName(path ?? "Obraz.png"));
        if (target is null) return false;
        SetStatus("Zapisywanie obrazu…");
        await Task.Run(() => files.Save(engine, target));
        path = target; dirty = false; savedRevision=engine.Revision;
        Changed(nameof(IsDirty)); Changed(nameof(DocumentName)); Changed(nameof(DocumentTitle));
        SetStatus("Zapisano obraz");
        return true;
    }
    private async Task<bool> CanDiscardAsync()
    {
        if (!dirty) return true;
        return await dialogs.ConfirmChangesAsync() switch
        {
            SaveDecision.Discard => true,
            SaveDecision.Save => await SaveCoreAsync(false),
            _ => false
        };
    }
    public async Task<bool> RequestCloseAsync()
    {
        if (busy) return false;
        FlushToolPreset();
        bool approved = false;
        CancelInteraction?.Invoke();
        engine.Cancel();
        SetBusy(true, transient: true);
        try { approved = await CanDiscardAsync(); }
        catch (Exception e)
        {
            SetStatus(Localizer.T("Operacja nie powiodła się. Dokument pozostał otwarty."));
            await dialogs.ShowErrorAsync(e is OutOfMemoryException ? Localizer.T("Brakuje pamięci. Wybierz mniejszy obraz.") : e.Message);
        }
        finally { SetBusy(false); }
        return approved;
    }
    public void Dispose() { engine.Dispose(); (dialogs as IDisposable)?.Dispose(); }
}




