using System.ComponentModel;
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
    private void RequestRender()
    {
        if (renderQueued) return;
        renderQueued = true;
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
    private void UpdateCursor() => Cursor=ToolCursors.Hidden;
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
        region=>model.Selection=region,model.Pick, action=>{ _=model.EditFromToolAsync(action,completeBeforeNextInput); },InvalidateVisual);
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        UpdatePointerAppearance(e.Pointer);
        if(pointer is not null || Document is null || vm is not { IsBusy:false } model) return;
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
            if(!deferredTouchAction && (tool is BucketTool or PickerTool or TextTool || tool is PolygonTool { Pending:false })) { session=null; tool=null; toolKey=null; }
            InvalidateVisual(); e.Handled=true;
        }
        catch(Exception error) { Fail(error); }
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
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
            if(tool is BrushTool)
            {
                foreach(var sample in e.GetIntermediatePoints(this))
                {
                    session.Pressure=PointerPolicy.Pressure(sample.Properties.Pressure,e.Pointer.Type==PointerType.Pen,session.Options.UsePenPressure,session.Pressure);
                    var p=sample.Position;
                    tool.Move(session,ToDocument(p.X,p.Y,Bounds.Width,Bounds.Height,Document.Width,Document.Height));
                }
            }
            else if(!deferredTouchAction) tool?.Move(session,Position(e));
            RequestRender(); e.Handled=true;
        }
        catch(Exception error) { Fail(error); }
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if(pointer!=e.Pointer || session is null) return;
        airbrushTimer.Stop();
        var captured=pointer; pointer=null; captured.Capture(null);
        if (e.Pointer.Type != PointerType.Touch && Document is not null) cursorPoint = Position(e);
        try
        {
            // Pen release commonly reports pressure zero; keep the last contact pressure.
            if(deferredTouchAction) tool?.Begin(session,Position(e)); else tool?.End(session,Position(e));
            deferredTouchAction=false;
            if(tool is not PolygonTool { Pending:true } && tool is not CurveTool { Pending:true }) { session=null; tool=null; toolKey=null; }
            InvalidateVisual(); e.Handled=true;
        }
        catch(Exception error) { Fail(error); }
    }
    private void Cancel()
    {
        airbrushTimer.Stop();
        if(session is not null) tool?.Cancel(session);
        session=null; tool=null; toolKey=null; deferredTouchAction=false;
        var captured=pointer; pointer=null; captured?.Capture(null); InvalidateVisual();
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
        var preview=vm?.IsBusy==false && session is null && (!usingPen || vm.IsTextTool) ? hover : null;
        string? iconPath=vm is null ? null : vm.SelectedTool.Name=="Figury" ? ToolPickers.ShapePaths[(int)vm.Shape] : vm.SelectedTool.Path;
        if(Document is { } document) context.Custom(new RasterOperation(new Rect(Bounds.Size),document,vm?.Selection,preview,vm?.SelectedTool.Name,vm?.Options,vm?.IsCropTool==true,cursorPoint,iconPath));
    }
    private sealed class RasterOperation(Rect bounds,RasterDocument document,SelectionRegion? selection,SKPoint? hover,string? toolName,ToolOptions? options,bool crop,SKPoint? cursorPoint,string? iconPath) : ICustomDrawOperation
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
            document.Render(canvas,(float)bounds.Width,(float)bounds.Height);

            canvas.Save();
            try
            {
                float scale=(float)bounds.Width/imageWidth;
                canvas.Scale(scale,(float)bounds.Height/imageHeight);
                if(hover is { } point && options is not null && toolName=="Tekst")
                {
                    canvas.Save();
                    if(selection is not null) { using var clip=selection.CreatePath(); canvas.ClipPath(clip); }
                    TextPainter.Draw(canvas,options,point);
                    var bounds=TextPainter.Measure(options,point);
                    if(bounds.Width>0 && bounds.Height>0)
                    {
                        float pad=4/scale, radius=4/scale;
                        var field=SKRect.Inflate(bounds,pad,pad);
                        using var framePaint=new SKPaint { Style=SKPaintStyle.Stroke,IsAntialias=true };
                        framePaint.Color=new SKColor(12,18,24,200); framePaint.StrokeWidth=2.4f/scale;
                        canvas.DrawRoundRect(field,radius,radius,framePaint);
                        framePaint.Color=SKColors.White; framePaint.StrokeWidth=1.1f/scale;
                        canvas.DrawRoundRect(field,radius,radius,framePaint);
                    }
                    canvas.Restore();
                }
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
        }
    }
}




