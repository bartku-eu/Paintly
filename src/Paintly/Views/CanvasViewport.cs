using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Paintly.Input;
using Paintly.ViewModels;

namespace Paintly.Views;

/// <summary>Owns touch navigation before events reach drawing tools or built-in scroll recognizers.</summary>
public sealed class CanvasViewport : ScrollViewer
{
    private sealed record Contact(IPointer Pointer, Point Position);
    private readonly Dictionary<int, Contact> contacts = new();
    private readonly Dictionary<int, IPointer> rejected = new();
    private readonly PointerPolicy policy = new();
    private readonly ViewportNavigation gesture = new();
    private bool navigating, releasing, transferring;
    protected override Type StyleKeyOverride => typeof(ScrollViewer);
    private MainViewModel? model;
    private DrawingSurface? Surface => Content as DrawingSurface ?? (Content as Panel)?.Children.OfType<DrawingSurface>().FirstOrDefault();
    private TextOverlayLayer? Overlay => (Content as Panel)?.Children.OfType<TextOverlayLayer>().FirstOrDefault();
    private bool IsCanvasSource(object? source)
    {
        if (source is not Visual visual || Surface is null) return false;
        if (ReferenceEquals(visual, Surface)) return true;
        if (Content is not Panel host) return false;
        return ReferenceEquals(visual, host) || visual.GetVisualAncestors().Contains(host);
    }

    public CanvasViewport()
    {
        AddHandler(PointerPressedEvent, Pressed, RoutingStrategies.Tunnel, true);
        AddHandler(PointerMovedEvent, Moved, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, Released, RoutingStrategies.Tunnel, true);
        AddHandler(PointerCaptureLostEvent, CaptureLost, RoutingStrategies.Bubble, true);
        AddHandler(KeyDownEvent, (_, e) => { if(e.Key==Key.Escape && Overlay?.HasActiveText != true) CancelInput(); }, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) => Bind();
        AttachedToVisualTree += (_, _) => Bind();
        DetachedFromVisualTree += (_, _) => { CancelInput(); if(model is not null) model.CancelInteraction-=CancelInput; model=null; };
    }
    private void Bind()
    {
        CancelInput(); if(model is not null) model.CancelInteraction-=CancelInput;
        model=DataContext as MainViewModel; if(model is not null) model.CancelInteraction+=CancelInput;
    }
    private static long Now => Environment.TickCount64;
    private void Pressed(object? sender, PointerPressedEventArgs e)
    {
        if(e.Pointer.Type==PointerType.Mouse && (contacts.Count>0 || policy.PenDown)) { e.Handled=true; return; }
        if(e.Pointer.Type==PointerType.Pen)
        {
            e.PreventGestureRecognition();
            CancelTouches(); if(Surface?.HasPointerContact==true) Surface.CancelInput();
            policy.PenSeen(Now,true); return;
        }
        if(e.Pointer.Type!=PointerType.Touch) return;
        e.PreventGestureRecognition();
        var props=e.GetCurrentPoint(this).Properties;
        if(model is not { IsBusy:false } || policy.SuppressTouch(Now,model.PalmProtection,props.ContactRect.Width,props.ContactRect.Height)
            || Surface?.Document?.HasStroke==true && contacts.Count==0)
        {
            rejected[e.Pointer.Id]=e.Pointer; e.Pointer.Capture(this); e.Handled=true; return;
        }
        contacts[e.Pointer.Id]=new(e.Pointer,e.GetPosition(this));
        bool textInteraction = model.SelectedTool.Name is "Tekst" or "Kursor";
        if(contacts.Count>=2 || (!model.DrawWithTouch && !textInteraction) || !IsCanvasSource(e.Source) || navigating)
        {
            bool wasNavigating=navigating; navigating=true;
            transferring=true;
            try { Surface?.CancelInput(); Overlay?.CommitAndDeselect(); foreach(var contact in contacts.Values) contact.Pointer.Capture(this); }
            finally { transferring=false; }
            if(!wasNavigating || contacts.Count<=2) Rebase();
            e.Handled=true;
        }
    }
    private void Moved(object? sender, PointerEventArgs e)
    {
        if(e.Pointer.Type==PointerType.Pen)
        {
            policy.PenSeen(Now,e.GetCurrentPoint(this).Properties.IsLeftButtonPressed);
            if(contacts.Count>0) { CancelTouches(); Surface?.CancelInput(); }
            return;
        }
        if(e.Pointer.Type!=PointerType.Touch) return;
        if(rejected.ContainsKey(e.Pointer.Id)) { e.Handled=true; return; }
        if(!contacts.TryGetValue(e.Pointer.Id,out var contact)) return;
        contacts[e.Pointer.Id]=contact with { Position=e.GetPosition(this) };
        if(!navigating) return;
        Apply(); e.Handled=true;
    }
    private void Released(object? sender, PointerReleasedEventArgs e)
    {
        if(e.Pointer.Type==PointerType.Pen) { policy.ReleasePen(Now); return; }
        if(e.Pointer.Type!=PointerType.Touch) return;
        if(rejected.Remove(e.Pointer.Id)) { Release(e.Pointer); e.Handled=true; return; }
        if(!contacts.ContainsKey(e.Pointer.Id)) return;
        if(navigating)
        {
            contacts[e.Pointer.Id]=new(e.Pointer,e.GetPosition(this)); Apply();
            contacts.Remove(e.Pointer.Id); Release(e.Pointer);
            if(contacts.Count>0) Rebase(); else navigating=false;
            e.Handled=true;
        }
        else contacts.Remove(e.Pointer.Id); // DrawingSurface owns release and commit for a single finger.
    }
    private (Point Center, double Distance) Geometry()
    {
        using var values=contacts.Values.GetEnumerator(); values.MoveNext(); var a=values.Current.Position;
        if(!values.MoveNext()) return (a,0);
        var b=values.Current.Position; return (new((a.X+b.X)/2,(a.Y+b.Y)/2),Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2)));
    }
    private void Rebase()
    {
        if(model is null || Surface?.TranslatePoint(default,this) is not { } origin) return;
        var (center,distance)=Geometry(); gesture.Begin(center,distance,model.Zoom,origin);
    }
    private void Apply()
    {
        if(contacts.Count==0 || model is null || Surface is not { } surface) return;
        var (center,distance)=Geometry(); double zoom=gesture.Zoom(distance);
        if(Math.Abs(model.Zoom-zoom)>.001) { model.Zoom=zoom; UpdateLayout(); }
        if(surface.TranslatePoint(default,this) is { } origin) Offset+=gesture.OffsetDelta(origin,center,model.Zoom);
    }
    private void Release(IPointer pointer)
    {
        releasing=true;
        try { if(pointer.Captured==this) pointer.Capture(null); }
        finally { releasing=false; }
    }
    private void CaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if(releasing || transferring) return;
        // Capturing a first drawing finger for a second-finger gesture intentionally loses the surface capture.
        if(e.Pointer.Captured==this) return;
        if(contacts.Remove(e.Pointer.Id)) { Surface?.CancelInput(); if(contacts.Count>0) Rebase(); else navigating=false; }
        rejected.Remove(e.Pointer.Id);
        if(e.Pointer.Type==PointerType.Pen) policy.ReleasePen(Now);
    }
    private void CancelTouches()
    {
        var pointers=contacts.Values.Select(c=>c.Pointer).Concat(rejected.Values).ToArray();
        contacts.Clear(); rejected.Clear(); navigating=false;
        foreach(var pointer in pointers) Release(pointer);
    }
    public void CancelInput() { CancelTouches(); Surface?.CancelInput(); Overlay?.CommitAndDeselect(); if(policy.PenDown) policy.ReleasePen(Now); }
    public void FitToView()
    {
        CancelInput();
        if(model is null || Surface?.Document is not { } document) return;
        double width=Math.Max(1,Bounds.Width-Padding.Left-Padding.Right),height=Math.Max(1,Bounds.Height-Padding.Top-Padding.Bottom);
        model.Zoom=Math.Clamp(Math.Min(width/document.Width,height/document.Height)*100,10,100);
        UpdateLayout(); Offset=default;
    }
}
