using Paintly.Drawing;
using Paintly.Tools;
using Paintly.Services;
using Avalonia.Media;
using SkiaSharp;
namespace Paintly.ViewModels;
public sealed partial class MainViewModel
{
    private readonly List<AsyncCommand> editingCommands = new();
    private long savedRevision;
    public event Action? VisualChanged;
    public event Action? CancelInteraction;
    private SelectionRegion? selection;
    public SelectionRegion? Selection { get => selection; set { selection=value; engine.ClipRegion=value; Changed(); RefreshCommands(); VisualChanged?.Invoke(); } }
    public bool HasSelection => selection is not null;
    public string[] Shapes { get; } = ShapeCatalog.Items.Select(s=>s.Name).ToArray();
    private int shapeIndex=2;
    public int ShapeIndex { get=>shapeIndex; set { shapeIndex=Math.Clamp(value,0,Shapes.Length-1); Changed(); Changed(nameof(ShapeIconGeometry)); Changed(nameof(ShapeLabel)); CancelInteraction?.Invoke(); } }
    public ShapeKind Shape => (ShapeKind)ShapeIndex;
    public Geometry ShapeIconGeometry => Geometry.Parse(ShapeCatalog.Items[ShapeIndex].IconPath);
    public string ShapeLabel => Localizer.T(Shapes[ShapeIndex]);
    private bool fillShape, lasso;
    public bool FillShape { get=>fillShape; set { fillShape=value; Changed(); } }
    public bool Lasso { get=>lasso; set { lasso=value; Changed(); CancelInteraction?.Invoke(); } }
    public string CropButtonText => IsCropTool?"Zastosuj kadrowanie (Enter)":"Kadruj zaznaczenie";
    public string CropShortText => IsCropTool ? Localizer.T("Zastosuj") : Localizer.T("Kadruj");
    public bool IsCropTool => SelectedTool.Name=="Kadrowanie";
    public bool IsShapeTool => SelectedTool.Name=="Figury";
    public bool IsTextTool => SelectedTool.Name=="Tekst";
    public bool IsCursorTool => SelectedTool.Name=="Kursor";
    private bool activeTextBox;
    public bool HasActiveTextBox => activeTextBox;
    /// <summary>Set by the text overlay; the Cursor tool exposes text styling only while a box is selected.</summary>
    public void SetActiveTextBox(bool active)
    {
        if (activeTextBox == active) return;
        activeTextBox = active;
        Changed(nameof(HasActiveTextBox)); Changed(nameof(ShowsTextStyle)); Changed(nameof(ShowsOpacity)); Changed(nameof(ShowsPaintOpacity));
    }
    public bool ShowsTextStyle => IsTextTool || (IsCursorTool && activeTextBox);
    public bool ShowsPaintOpacity => ShowsOpacity && !ShowsTextStyle;
    public bool IsLassoOption => SelectedTool.Name == "Zaznaczanie";
    public bool ShowsCropAction => SelectedTool.Name is "Zaznaczanie" or "Kadrowanie";
    public bool IsWandTool => SelectedTool.Name == "Różdżka";
    public bool HasSlimSettings => ShowsSize || ShowsOpacity || IsLassoOption || ShowsCropAction || IsMoveTool || IsWandTool;
    public bool IsBucketTool => SelectedTool.Name=="Wiadro";
    public bool IsBrushTool => SelectedTool.Group=="Rysowanie";
    public bool ShowsSize => IsBrushTool || IsShapeTool;
    public bool ShowsOpacity => IsBrushTool || IsBucketTool || ShowsTextStyle || IsShapeTool;
    public bool IsSelectionTool => SelectedTool.Name is "Zaznaczanie" or "Kadrowanie" or "Przesuwanie";
    public bool IsMoveTool => SelectedTool.Name == "Przesuwanie";
    public bool ShowsTransparentMove => SelectedTool.Name is "Zaznaczanie" or "Przesuwanie";
    public bool WandContiguous { get=>Settings.WandContiguous; set { if(Settings.WandContiguous==value) return; Settings.WandContiguous=value; SaveSettings(); Changed(); CancelInteraction?.Invoke(); } }
    public string ToolHelp => SelectedTool.Name switch
    {
        "Figury" => Localizer.T("Krzywa: końce, potem punkt wygięcia. Wielokąt: klikaj wierzchołki, Enter kończy. Escape anuluje."),
        "Kursor" => Localizer.T("Kliknij pole tekstowe, aby je edytować. Przeciągnij za ramkę, aby przesunąć pole, lub za uchwyt, aby zmienić rozmiar. Delete usuwa zaznaczone pole."),
        "Tekst" => Localizer.T("Kliknij płótno, aby wstawić pole tekstowe i od razu pisać. Uchwyty zmieniają rozmiar i zawijają tekst."),
        "Zaznaczanie" => Localizer.T("Przeciągnij zaznaczenie. Zmiana narzędzia zachowuje obszar; Escape usuwa zaznaczenie."),
        "Przesuwanie" => Localizer.T("Przeciągnij piksele zaznaczenia. Puszczenie zatwierdza, Escape anuluje."),
        "Kadrowanie" => Localizer.T("Przeciągnij kadr. Ciemny obszar zostanie usunięty. Enter lub Zastosuj zatwierdza, Escape anuluje."),
        "Różdżka" => Localizer.T("Kliknij obszar, aby zaznaczyć podobne piksele. Shift dodaje, Ctrl odejmuje, Escape czyści."),
        "Gumka" => engine.EraseColor.Alpha==0 ? Localizer.T("Gumka czyści do przezroczystości.") : Localizer.T("Gumka czyści do koloru tła dokumentu (białego)."),
        _ => Brushes.BrushCatalog.Find(SelectedTool.Name)?.LocalDescription ?? Localizer.T("Rysowanie i wypełnianie respektują aktywne zaznaczenie.")
    };
    private double tolerance=32,fontSize=36;
    private string text="Tekst", fontFamily="Segoe UI";
    private bool bold, italic;
    public double Tolerance { get=>tolerance; set { tolerance=Math.Clamp(value,0,255); Changed(); } }
    public double FontSize { get=>fontSize; set { fontSize=Math.Clamp(value,6,300); Changed(); } }
    public string Text { get=>text; set { text=value; Changed(); } }
    public string FontFamily { get=>fontFamily; set { fontFamily=value; Changed(); } }
    public bool Bold { get=>bold; set { bold=value; Changed(); } }
    public bool Italic { get=>italic; set { italic=value; Changed(); } }
    public SKColor ActiveColor => SelectedColor is ISolidColorBrush b ? new(b.Color.R,b.Color.G,b.Color.B) : SKColors.Black;
    // Stabilization is allowed to smooth tremor but not to trail the pen tip by more than one screen pixel.
    public ToolOptions Options => new(ActiveColor,(float)BrushSize,(byte)Math.Round(Opacity*255/100),Shape,FillShape,(int)Tolerance,Text,FontFamily,(float)FontSize,Bold,Italic,(float)Stabilization,UsePenPressure,
        (float)(1.0/Math.Max(.1,Zoom/100)), Settings.SpecialColor is "gold" or "rainbow" ? Settings.SpecialColor : null, AlphaMove, WandContiguous, SecondarySkColor);
    public AsyncCommand UndoCommand { get; private set; } = null!;
    public AsyncCommand RedoCommand { get; private set; } = null!;
    public AsyncCommand CopyCommand { get; private set; } = null!;
    public AsyncCommand CutCommand { get; private set; } = null!;
    public AsyncCommand PasteCommand { get; private set; } = null!;
    public AsyncCommand DeleteCommand { get; private set; } = null!;
    public AsyncCommand SelectAllCommand { get; private set; } = null!;
    public AsyncCommand DeselectCommand { get; private set; } = null!;
    public AsyncCommand CropCommand { get; private set; } = null!;
    public AsyncCommand ResizeCommand { get; private set; } = null!;
    public AsyncCommand RotateRightCommand { get; private set; } = null!;
    public AsyncCommand RotateLeftCommand { get; private set; } = null!;
    public AsyncCommand Rotate180Command { get; private set; } = null!;
    public AsyncCommand FlipHorizontalCommand { get; private set; } = null!;
    public AsyncCommand FlipVerticalCommand { get; private set; } = null!;
    private AsyncCommand Command(Func<Task> action, Func<bool>? enabled=null)
    { var cmd=new AsyncCommand(()=>PerformAsync(action),()=>!busy && (enabled?.Invoke()??true)); editingCommands.Add(cmd); return cmd; }
    private void InitializeEditing()
    {
        UndoCommand=Command(()=>Modify(()=>engine.Undo()),()=>engine.CanUndo);
        RedoCommand=Command(()=>Modify(()=>engine.Redo()),()=>engine.CanRedo);
        CopyCommand=Command(()=>CopyAsync(false)); CutCommand=Command(()=>CopyAsync(true));
        PasteCommand=Command(PasteAsync);
        DeleteCommand=Command(()=>Modify(()=>engine.Delete(Selection)),()=>HasSelection);
        SelectAllCommand=Command(()=>{ Selection=SelectionRegion.Rectangle(new(0,0),new(engine.Width,engine.Height)); return Task.CompletedTask; });
        DeselectCommand=Command(()=>{ Selection=null; return Task.CompletedTask; },()=>HasSelection);
        CropCommand=Command(()=>Modify(()=>engine.Crop(Selection!),true),()=>HasSelection);
        ResizeCommand=Command(async()=>{ var dimensions=await dialogs.ResizeAsync(engine.Width,engine.Height); if(dimensions is not null) await Modify(()=>engine.Resize(dimensions.Width,dimensions.Height),true); });
        RotateRightCommand=TransformCommand(ImageTransform.RotateRight); RotateLeftCommand=TransformCommand(ImageTransform.RotateLeft); Rotate180Command=TransformCommand(ImageTransform.Rotate180);
        FlipHorizontalCommand=TransformCommand(ImageTransform.FlipHorizontal); FlipVerticalCommand=TransformCommand(ImageTransform.FlipVertical);
    }
    private AsyncCommand TransformCommand(ImageTransform transform) => Command(async ()=>
    {
        var region = Selection;
        if (region is null) { await Modify(()=>engine.Transform(transform),true); return; }
        SelectionRegion? updated = null;
        await Task.Run(()=> { updated = engine.TransformSelection(region, transform); });
        Selection = updated!;
        RefreshDocument();
    });
    private void RefreshCommands() { foreach(var c in editingCommands) c.Refresh(); Changed(nameof(HasSelection)); }
    private void RefreshDocument(bool clearSelection=false)
    {
        if(clearSelection) Selection=null;
        dirty=engine.Revision!=savedRevision;
        Changed(nameof(IsDirty)); Changed(nameof(DocumentName)); Changed(nameof(DocumentTitle)); Changed(nameof(Document)); Changed(nameof(CanvasWidth)); Changed(nameof(CanvasHeight));
        RefreshCommands(); VisualChanged?.Invoke();
    }
    private async Task Modify(Action action,bool clearSelection=false) { await Task.Run(action); RefreshDocument(clearSelection); }
    private async Task CopyAsync(bool cut)
    {
        var payload=await Task.Run(()=> { using var copy=engine.Extract(Selection); using var image=SKImage.FromBitmap(copy); using var data=image.Encode(SKEncodedImageFormat.Png,100); return data.ToArray(); });
        await dialogs.SetClipboardImageAsync(payload);
        if(cut) await Modify(()=>engine.Delete(Selection));
        SetStatus(cut?Localizer.T("Wycięto do schowka"):Localizer.T("Skopiowano do schowka"));
    }
    private async Task PasteAsync()
    {
        var bytes=await dialogs.GetClipboardImageAsync();
        if(bytes is null) { SetStatus(Localizer.T("Schowek nie zawiera obrazu.")); return; }
        var b=Selection?.Bounds(engine.Width,engine.Height) ?? new SKRectI(0,0,0,0);
        await Modify(()=>
        {
            using var stream=new MemoryStream(bytes); using var codec=SKCodec.Create(stream)??throw new InvalidDataException(Localizer.T("Nieprawidłowy obraz w schowku."));
            RasterDocument.ValidateSize(codec.Info.Width,codec.Info.Height);
            using var image=new SKBitmap(codec.Info.Width,codec.Info.Height,SKColorType.Bgra8888,SKAlphaType.Premul);
            if(codec.GetPixels(image.Info,image.GetPixels())!=SKCodecResult.Success) throw new InvalidDataException(Localizer.T("Nie można wkleić obrazu."));
            engine.Paste(image,b.Left,b.Top);
        });
        SetStatus(Localizer.T("Wklejono w lewym górnym rogu zaznaczenia lub płótna."));
    }
    public async Task EditFromToolAsync(Action action, bool completeBeforeNextInput = false)
    {
        if(busy) return;
        SetBusy(true,transient:true);
        try
        {
            if(completeBeforeNextInput)
            {
                // Finish the pen stroke before a queued press can encounter the busy guard.
                action();
                RefreshDocument();
            }
            else await Modify(action);
        }
        catch(Exception e) { engine.Cancel(); await dialogs.ShowErrorAsync(e.Message); }
        finally { SetBusy(false); VisualChanged?.Invoke(); }
    }
    public Task ReportErrorAsync(Exception e) => dialogs.ShowErrorAsync(e.Message);
    private Guid? editingTextId;
    /// <summary>Text box currently edited by the native overlay; the raster renderer skips it to avoid double drawing.</summary>
    public Guid? EditingTextId { get => editingTextId; set { if(editingTextId==value) return; editingTextId=value; Changed(); } }
    /// <summary>Called by the text overlay after live changes (redraw) or a committed text edit (dirty state, undo/redo).</summary>
    public void NotifyTextChanged(bool committed)
    {
        if(committed)
        {
            dirty=engine.Revision!=savedRevision;
            Changed(nameof(IsDirty)); Changed(nameof(DocumentName)); Changed(nameof(DocumentTitle)); RefreshCommands();
        }
        VisualChanged?.Invoke();
    }
    public void Pick(SKColor c) => SelectedColor=new SolidColorBrush(Color.FromRgb(c.Red,c.Green,c.Blue));
    public void PickSecondary(SKColor c) => SetSecondaryHex($"#{c.Red:X2}{c.Green:X2}{c.Blue:X2}");
    private void ToolChanged()
    {
        CancelInteraction?.Invoke();
        foreach(var property in new[]{nameof(CropButtonText),nameof(CropShortText),nameof(IsCropTool),nameof(IsShapeTool),nameof(IsTextTool),nameof(IsCursorTool),nameof(ShowsTextStyle),nameof(ShowsPaintOpacity),nameof(IsLassoOption),nameof(ShowsCropAction),nameof(IsWandTool),nameof(HasSlimSettings),nameof(IsBucketTool),nameof(IsSelectionTool),nameof(IsMoveTool),nameof(ShowsTransparentMove),nameof(IsBrushTool),nameof(ShowsSize),nameof(ShowsOpacity),nameof(ToolHelp)}) Changed(property);
        SetStatus(ToolTitle+" · "+ToolHelp);
    }
}






