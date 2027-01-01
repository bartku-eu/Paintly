using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using Paintly.Brushes;
using Paintly.Drawing;
using Paintly.Input;
using Paintly.Services;
using Paintly.Tools;
using Paintly.ViewModels;
using SkiaSharp;
namespace Paintly.Views;
public sealed class DrawingSurface : Control
{
    public static readonly StyledProperty<RasterDocument?> DocumentProperty = AvaloniaProperty.Register<DrawingSurface,RasterDocument?>(nameof(Document));
    public RasterDocument? Document { get=>GetValue(DocumentProperty); set=>SetValue(DocumentProperty,value); }
    private ITool? tool;
    private ToolContext? session;
    private IPointer? pointer;
    private string? toolKey;
    private MainViewModel? vm;
    private SKPoint? hover;
    private SKPoint? cursorPoint;
    private bool deferredTouchAction;
    private bool usingPen;
    private readonly DispatcherTimer airbrushTimer = new() { Interval=TimeSpan.FromMilliseconds(33) };
    private bool renderQueued;
    private bool diagActive;
    private long diagStrokeStart, diagLastMoveStamp, diagLastInputStamp, diagRenderRequestStamp, diagRenderSequence;
    private int diagEvents, diagSamples, diagFrames;
    private double diagHandlerSum, diagHandlerMax, diagDrawSum, diagDrawMax, diagFrameAgeSum, diagFrameAgeMax, diagLagMaxPx;
    private void RequestRender()
    {
        if (renderQueued) return;
        renderQueued = true;
        if (InputDiagnostics.Enabled) diagRenderRequestStamp = Stopwatch.GetTimestamp();
        Dispatcher.UIThread.Post(() => { renderQueued = false; InvalidateVisual(); }, DispatcherPriority.Render);
    }
    public DrawingSurface()
    {
        ClipToBounds=true; Focusable=true; Cursor=ToolCursors.Hidden;
        airbrushTimer.Tick+=(_,_)=>
        {
            if(pointer is null || session is null || vm?.IsBusy!=false) { airbrushTimer.Stop(); return; }
            try { session.Document.PulseBrush(); RequestRender(); } catch(Exception error) { Fail(error); }
        };
        AffectsRender<DrawingSurface>(DocumentProperty);
        DataContextChanged+=(_,_)=>BindViewModel();
        DetachedFromVisualTree+=(_,_)=>Unbind();
        AttachedToVisualTree+=(_,_)=>BindViewModel();
    }
    private void Unbind()
    {
        Cancel();
        if(vm is not null) { vm.VisualChanged-=InvalidateVisual; vm.CancelInteraction-=Cancel; vm.PropertyChanged-=OptionsChanged; }
        vm=null;
    }
    private void BindViewModel()
    {
        Unbind(); vm=DataContext as MainViewModel;
        if(vm is not null) { vm.VisualChanged+=InvalidateVisual; vm.CancelInteraction+=Cancel; vm.PropertyChanged+=OptionsChanged; UpdateCursor(); }
    }
    private static readonly Cursor ArrowCursor = new(StandardCursorType.Arrow);
    private static readonly Cursor TextCursor = new(StandardCursorType.Ibeam);
    private void UpdateCursor()
    {
        Cursor = vm?.SelectedTool.Name switch { "Kursor" => ArrowCursor, "Tekst" => TextCursor, _ => ToolCursors.Hidden };
    }
    private void UpdatePointerAppearance(IPointer input)
    {
        if(input.Type==PointerType.Touch || (pointer is not null && pointer!=input)) return;
        bool pen=input.Type==PointerType.Pen;
        if(usingPen==pen) return;
        usingPen=pen;
        hover=null;
        UpdateCursor();
        InvalidateVisual();
    }
    private void OptionsChanged(object? sender,PropertyChangedEventArgs e) { UpdateCursor(); RequestRender(); }
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        UpdatePointerAppearance(e.Pointer);
        if (Document is not null && e.Pointer.Type != PointerType.Touch) { cursorPoint = Position(e); RequestRender(); }
    }
    protected override void OnPointerExited(PointerEventArgs e) { hover=null; cursorPoint=null; RequestRender(); base.OnPointerExited(e); }
    public static SKPoint ToDocument(double x,double y,double viewWidth,double viewHeight,int imageWidth,int imageHeight)
        => new((float)(x*imageWidth/viewWidth),(float)(y*imageHeight/viewHeight));
    private SKPoint Position(PointerEventArgs e)
    {
        var p=e.GetPosition(this);
        return ToDocument(p.X,p.Y,Bounds.Width,Bounds.Height,Document!.Width,Document.Height);
    }
    private async void Fail(Exception error) { Cancel(); if(vm is not null) await vm.ReportErrorAsync(error); }
    private ToolContext Context(MainViewModel model, bool completeBeforeNextInput, bool secondary = false) => new(Document!,secondary ? model.Options with { Color=model.SecondarySkColor, Special=null } : model.Options,model.Selection,
        region=>model.Selection=region,model.Pick, action=>{ _=model.EditFromToolAsync(action,completeBeforeNextInput); },InvalidateVisual,model.PickSecondary);
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        var diagEntered = Stopwatch.GetTimestamp();
        base.OnPointerPressed(e);
        UpdatePointerAppearance(e.Pointer);
        if(pointer is not null || Document is null || vm is not { IsBusy:false } model) return;
        if(model.SelectedTool.Name is "Tekst" or "Kursor") return; // handled by the text overlay layer above the surface
        var properties=e.GetCurrentPoint(this).Properties;
        bool touch=e.Pointer.Type==PointerType.Touch;
        bool secondary=!touch && !properties.IsLeftButtonPressed && properties.IsRightButtonPressed;
        if(touch?!model.DrawWithTouch:!(properties.IsLeftButtonPressed || secondary)) return;
        e.PreventGestureRecognition();
        try
        {
            hover=null; Focus();
            string name=e.Pointer.Type==PointerType.Pen && (properties.IsEraser || properties.IsInverted)?"Gumka":model.SelectedTool.Name;
            string key=$"{name}:{model.Shape}:{model.Lasso}";
            if(key!=toolKey) { Cancel(); tool=ToolFactory.Create(name,model.Shape,model.Lasso); toolKey=key; }
            session=Context(model,e.Pointer.Type==PointerType.Pen && tool is BrushTool,secondary); var p=Position(e);
            session.Secondary=secondary;
            session.SelectionAdd=e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            session.SelectionSubtract=e.KeyModifiers.HasFlag(KeyModifiers.Control);
            cursorPoint=touch?null:p;
            session.Pressure=PointerPolicy.Pressure(properties.Pressure,e.Pointer.Type==PointerType.Pen,session.Options.UsePenPressure);
            deferredTouchAction=touch && tool is BucketTool or PickerTool or TextTool;
            if(deferredTouchAction) { pointer=e.Pointer; pointer.Capture(this); }
            else if(tool is PolygonTool polygon && e.ClickCount>1) { polygon.Complete(session); }
            else
            {
                tool!.Begin(session,p);
                if(tool is not (BucketTool or PickerTool or TextTool)) { pointer=e.Pointer; pointer.Capture(this); }
                if(name=="Aerograf") airbrushTimer.Start();
            }
            if (InputDiagnostics.Enabled && session is not null) BeginDiagnostics(e, model, session, p, diagEntered);
            if(!deferredTouchAction && (tool is BucketTool or PickerTool or TextTool || tool is PolygonTool { Pending:false })) { session=null; tool=null; toolKey=null; if (diagActive) diagActive=false; }
            InvalidateVisual(); e.Handled=true;
        }
        catch(Exception error) { Fail(error); }
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var diagEntered = Stopwatch.GetTimestamp();
        base.OnPointerMoved(e);
        UpdatePointerAppearance(e.Pointer);
        if(Document is null || vm?.IsBusy!=false) return;
        if(e.Pointer.Type==PointerType.Touch && pointer!=e.Pointer) return;
        bool touch=e.Pointer.Type==PointerType.Touch;
        var pointerPos=Position(e);
        cursorPoint=touch?null:pointerPos;
        bool penEraser=e.Pointer.Type==PointerType.Pen && (e.Properties.IsEraser || e.Properties.IsInverted);
        hover=session is null && !touch && !penEraser ? pointerPos : null;
        RequestRender();
        if(session is null) return;
        if(pointer!=e.Pointer && tool is not PolygonTool { Pending:true } && tool is not CurveTool { Pending:true }) return;
        try
        {
            if (InputDiagnostics.Enabled && diagActive) diagLastInputStamp = diagEntered;
            int diagSamplesCount = 0, diagStampsBefore = 0;
            SKPoint diagFirst = pointerPos, diagLast = pointerPos;
            if (session.Document.TryGetBrushDebug(out _, out var stampsBeforeDebug, out _)) diagStampsBefore = stampsBeforeDebug;
            if(tool is BrushTool)
            {
                foreach(var sample in e.GetIntermediatePoints(this))
                {
                    session.Pressure=PointerPolicy.Pressure(sample.Properties.Pressure,e.Pointer.Type==PointerType.Pen,session.Options.UsePenPressure,session.Pressure);
                    var p=sample.Position;
                    var docPoint=ToDocument(p.X,p.Y,Bounds.Width,Bounds.Height,Document.Width,Document.Height);
                    if (diagSamplesCount == 0) diagFirst = docPoint;
                    diagLast = docPoint;
                    diagSamplesCount++;
                    tool.Move(session,docPoint);
                }
            }
            else if(!deferredTouchAction) { diagSamplesCount = 1; diagFirst = diagLast = Position(e); tool?.Move(session, diagLast); }
            RequestRender(); e.Handled=true;
            if (InputDiagnostics.Enabled && diagActive) LogMove(e, diagEntered, diagSamplesCount, diagFirst, diagLast, pointerPos, diagStampsBefore);
        }
        catch(Exception error) { Fail(error); }
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        var diagEntered = Stopwatch.GetTimestamp();
        base.OnPointerReleased(e);
        if(pointer!=e.Pointer || session is null) return;
        airbrushTimer.Stop();
        var captured=pointer; pointer=null; captured.Capture(null);
        if (e.Pointer.Type != PointerType.Touch && Document is not null) cursorPoint = Position(e);
        try
        {
            // Pen release commonly reports pressure zero; keep the last contact pressure.
            if(deferredTouchAction) tool?.Begin(session,Position(e)); else tool?.End(session,Position(e));
            if (InputDiagnostics.Enabled && diagActive) EndDiagnostics(e, diagEntered);
            deferredTouchAction=false;
            if(tool is not PolygonTool { Pending:true } && tool is not CurveTool { Pending:true }) { session=null; tool=null; toolKey=null; }
            InvalidateVisual(); e.Handled=true;
        }
        catch(Exception error) { Fail(error); }
    }
    private void Cancel()
    {
        if (InputDiagnostics.Enabled && diagActive)
        {
            diagActive = false;
            InputDiagnostics.Write($"CANCEL t_ms={InputDiagnostics.F(InputDiagnostics.NowMs)} stroke_ms={InputDiagnostics.F(Stopwatch.GetElapsedTime(diagStrokeStart, Stopwatch.GetTimestamp()).TotalMilliseconds)}");
        }
        airbrushTimer.Stop();
        if(session is not null) tool?.Cancel(session);
        session=null; tool=null; toolKey=null; deferredTouchAction=false;
        var captured=pointer; pointer=null; captured?.Capture(null); InvalidateVisual();
    }
    private static string DiagMem(RasterDocument? doc)
    {
        var process = Process.GetCurrentProcess(); process.Refresh();
        return $"ws_mb={InputDiagnostics.F(process.WorkingSet64 / 1048576.0)} priv_mb={InputDiagnostics.F(process.PrivateMemorySize64 / 1048576.0)} gc_mb={InputDiagnostics.F(GC.GetTotalMemory(false) / 1048576.0)} gc0={GC.CollectionCount(0)} gc1={GC.CollectionCount(1)} gc2={GC.CollectionCount(2)} sk_cache_mb={InputDiagnostics.F(SKGraphics.GetResourceCacheTotalBytesUsed() / 1048576.0)} history_mb={InputDiagnostics.F((doc?.HistoryBytes ?? 0) / 1048576.0)}";
    }

    private void BeginDiagnostics(PointerEventArgs e, MainViewModel model, ToolContext context, SKPoint p, long entered)
    {
        diagActive = true; diagStrokeStart = entered; diagLastMoveStamp = 0; diagLastInputStamp = entered;
        diagRenderRequestStamp = 0; diagEvents = 1; diagSamples = 1; diagFrames = 0;
        diagHandlerSum = diagHandlerMax = diagDrawSum = diagDrawMax = diagFrameAgeSum = diagFrameAgeMax = diagLagMaxPx = 0;
        var doc = context.Document;
        int stamps = doc.TryGetBrushDebug(out _, out var stampCount, out _) ? stampCount : 0;
        var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        InputDiagnostics.Write($"PRESS t_ms={InputDiagnostics.F(InputDiagnostics.NowMs)} type={e.Pointer.Type} tool={model.SelectedTool.Name} shape={model.Shape} size={InputDiagnostics.F(model.BrushSize)} opacity={InputDiagnostics.F(model.Opacity)} stab={InputDiagnostics.F(model.Stabilization)} penPressure={model.UsePenPressure} doc={doc.Width}x{doc.Height} zoom={InputDiagnostics.F(model.Zoom)} view={InputDiagnostics.F(Bounds.Width)}x{InputDiagnostics.F(Bounds.Height)} scale={InputDiagnostics.F(scale)} pressure={InputDiagnostics.F(context.Pressure)} pts={e.GetIntermediatePoints(this).Count} p={InputDiagnostics.S(p)} handler_ms={InputDiagnostics.F(InputDiagnostics.ElapsedMs(entered))} stamps={stamps} {DiagMem(doc)}");
    }

    private void LogMove(PointerEventArgs e, long entered, int samples, SKPoint firstProcessed, SKPoint lastProcessed, SKPoint eventPoint, int stampsBefore)
    {
        if (session is null) return;
        diagEvents++; diagSamples += samples;
        var handler = InputDiagnostics.ElapsedMs(entered);
        diagHandlerSum += handler; diagHandlerMax = Math.Max(diagHandlerMax, handler);
        var brush = session.Document.TryGetBrushDebug(out var tip, out var stampsAfter, out _);
        var stampDelta = brush ? Math.Max(0, stampsAfter - stampsBefore) : 0;
        var lagDoc = brush ? SKPoint.Distance(eventPoint, tip) : 0;
        var lagScreen = lagDoc * (vm?.Zoom ?? 100) / 100.0;
        diagLagMaxPx = Math.Max(diagLagMaxPx, lagScreen);
        var gapBase = diagLastMoveStamp == 0 ? diagStrokeStart : diagLastMoveStamp;
        var gap = InputDiagnostics.BetweenMs(gapBase, entered);
        diagLastMoveStamp = entered;
        InputDiagnostics.Write($"MOVE t_ms={InputDiagnostics.F(InputDiagnostics.NowMs)} type={e.Pointer.Type} samples={samples} gap_ms={InputDiagnostics.F(gap)} handler_ms={InputDiagnostics.F(handler)} lag_screen_px={InputDiagnostics.F(lagScreen)} lag_doc_px={InputDiagnostics.F(lagDoc)} stamps={stampDelta} total_stamps={(brush ? stampsAfter : 0)} pressure={InputDiagnostics.F(session.Pressure)} first={InputDiagnostics.S(firstProcessed)} last={InputDiagnostics.S(lastProcessed)} event={InputDiagnostics.S(eventPoint)}");
    }

    private void EndDiagnostics(PointerReleasedEventArgs e, long entered)
    {
        diagActive = false;
        var doc = Document;
        var stamps = doc is not null && doc.TryGetBrushDebug(out _, out var brushStamps, out _) ? brushStamps : 0;
        var strokeMs = InputDiagnostics.BetweenMs(diagStrokeStart, entered);
        var endHandler = InputDiagnostics.ElapsedMs(entered);
        InputDiagnostics.Write($"RELEASE t_ms={InputDiagnostics.F(InputDiagnostics.NowMs)} type={e.Pointer.Type} stroke_ms={InputDiagnostics.F(strokeMs)} end_handler_ms={InputDiagnostics.F(endHandler)} events={diagEvents} samples={diagSamples} frames={diagFrames} avg_handler_ms={InputDiagnostics.F(diagEvents > 0 ? diagHandlerSum / diagEvents : 0)} max_handler_ms={InputDiagnostics.F(diagHandlerMax)} avg_frame_age_ms={InputDiagnostics.F(diagFrames > 0 ? diagFrameAgeSum / diagFrames : 0)} max_frame_age_ms={InputDiagnostics.F(diagFrameAgeMax)} avg_doc_render_ms={InputDiagnostics.F(diagFrames > 0 ? diagDrawSum / diagFrames : 0)} max_doc_render_ms={InputDiagnostics.F(diagDrawMax)} max_lag_screen_px={InputDiagnostics.F(diagLagMaxPx)} stamps={stamps} p={InputDiagnostics.S(Position(e))} {DiagMem(doc)}");
    }

    private void RecordFrame(long frameSeq, long callStamp, long requestStamp, long inputStamp, long drawStart, long drawEnd, long cursorEnd, int docWidth, int docHeight, SKRect? previewBounds)
    {
        if (!InputDiagnostics.Enabled || !diagActive) return;
        var callToCustom = InputDiagnostics.BetweenMs(callStamp, drawStart);
        var requestToCustom = InputDiagnostics.BetweenMs(requestStamp, drawStart);
        var inputToDone = InputDiagnostics.BetweenMs(inputStamp, cursorEnd);
        var drawMs = InputDiagnostics.BetweenMs(drawStart, drawEnd);
        var cursorMs = InputDiagnostics.BetweenMs(drawEnd, cursorEnd);
        diagFrames++; diagDrawSum += drawMs; diagDrawMax = Math.Max(diagDrawMax, drawMs);
        diagFrameAgeSum += inputToDone; diagFrameAgeMax = Math.Max(diagFrameAgeMax, inputToDone);
        var bounds = previewBounds is { } b
            ? $"{InputDiagnostics.F(b.Width)}x{InputDiagnostics.F(b.Height)}@ {InputDiagnostics.F(b.Left)},{InputDiagnostics.F(b.Top)}"
            : "none";
        InputDiagnostics.Write($"FRAME seq={frameSeq} t_ms={InputDiagnostics.F(InputDiagnostics.NowMs)} call_to_custom_ms={InputDiagnostics.F(callToCustom)} req_to_custom_ms={InputDiagnostics.F(requestToCustom)} input_to_done_ms={InputDiagnostics.F(inputToDone)} doc_render_ms={InputDiagnostics.F(drawMs)} cursor_ms={InputDiagnostics.F(cursorMs)} doc={docWidth}x{docHeight} preview_bounds={bounds}");
    }

    public void CancelInput() => Cancel();
    public bool HasPointerContact => pointer is not null;
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    { base.OnPropertyChanged(change); if(change.Property==DocumentProperty) Cancel(); }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    { if(pointer==e.Pointer) Cancel(); base.OnPointerCaptureLost(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        try
        {
            if(e.Key==Key.Escape) { Cancel(); if(vm is not null) vm.Selection=null; e.Handled=true; }
            if(e.Key==Key.Enter && vm is { IsCropTool:true,HasSelection:true } model) { model.CropCommand.Execute(null); e.Handled=true; }
            if(e.Key==Key.Enter && session is not null && tool is PolygonTool polygon) { polygon.Complete(session); InvalidateVisual(); e.Handled=true; }
        }
        catch(Exception error) { Fail(error); }
        base.OnKeyDown(e);
    }
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        string? iconPath=vm is null ? null : vm.SelectedTool.Name=="Figury" ? ToolPickers.ShapePaths[(int)vm.Shape] : vm.SelectedTool.Path;
        if(Document is { } document) context.Custom(new RasterOperation(new Rect(Bounds.Size),document,vm?.Selection,vm?.SelectedTool.Name,vm?.Options,vm?.IsCropTool==true,cursorPoint,iconPath,vm?.EditingTextId,this,++diagRenderSequence,Stopwatch.GetTimestamp(),diagRenderRequestStamp,diagLastInputStamp));
    }
    private sealed class RasterOperation(Rect bounds,RasterDocument document,SelectionRegion? selection,string? toolName,ToolOptions? options,bool crop,SKPoint? cursorPoint,string? iconPath,Guid? editingTextId,DrawingSurface surface,long frameSeq,long callStamp,long requestStamp,long inputStamp) : ICustomDrawOperation
    {
        private readonly int imageWidth=document.Width, imageHeight=document.Height;
        private readonly float imageScale=(float)(bounds.Width/document.Width);
        public Rect Bounds=>bounds;
        public bool HitTest(Point p)=>bounds.Contains(p);
        public bool Equals(ICustomDrawOperation? other)=>false;
        public void Dispose() { }
        public void Render(ImmediateDrawingContext context)
        {
            var feature=context.TryGetFeature<ISkiaSharpApiLeaseFeature>(); if(feature is null) return;
            using var lease=feature.Lease(); var canvas=lease.SkCanvas;
            var drawStart=Stopwatch.GetTimestamp();
            document.Render(canvas,(float)bounds.Width,(float)bounds.Height,editingTextId);
            var drawEnd=Stopwatch.GetTimestamp();

            canvas.Save();
            try
            {
                float scale=(float)bounds.Width/imageWidth;
                canvas.Scale(scale,(float)bounds.Height/imageHeight);
                if(selection is not null)
                {
                    using var path=selection.CreatePath();
                    if(crop)
                    {
                        canvas.Save(); canvas.ClipPath(path,SKClipOperation.Difference,true);
                        using var dim=new SKPaint { Color=new SKColor(0,0,0,150) }; canvas.DrawRect(0,0,imageWidth,imageHeight,dim); canvas.Restore();
                    }
                    using var paint=new SKPaint { Style=SKPaintStyle.Stroke, StrokeWidth=1.5f/scale, Color=SKColors.White, IsAntialias=true };
                    canvas.DrawPath(path,paint);
                    using var dash=SKPathEffect.CreateDash([5/scale,5/scale],0);
                    paint.Color=SKColors.Black; paint.PathEffect=dash; canvas.DrawPath(path,paint);
                }
            }
            finally { canvas.Restore(); }
            if(cursorPoint is { } cursor && options is not null && toolName is not null && !string.IsNullOrWhiteSpace(toolName))
                ToolCursorOverlay.Draw(canvas,ToolCursorOverlay.Compute(bounds,imageWidth,imageHeight,cursor,options,toolName),iconPath);
            var cursorEnd=Stopwatch.GetTimestamp();
            surface.RecordFrame(frameSeq,callStamp,requestStamp,inputStamp,drawStart,drawEnd,cursorEnd,imageWidth,imageHeight,document.DebugBrushBounds);
        }
    }
}




