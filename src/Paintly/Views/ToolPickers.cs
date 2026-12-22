using Paintly.Tools;
using Avalonia.Automation;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Data;
using Avalonia.Threading;
using Paintly.ViewModels;
using Paintly.Models;
using System.ComponentModel;
using Paintly.Services;
namespace Paintly.Views;
public static class ToolPickers
{
    public static string[] ShapePaths { get; } = ShapeCatalog.Items.Select(s=>s.IconPath).ToArray();
    public static Control Icon(string data,Control owner,double size=24)
    {
        // Scale the geometry to the icon box and centre it, so narrow or wide glyphs do not sit off-centre.
        var geometry=Geometry.Parse(data); var bounds=geometry.Bounds;
        double scale=bounds.Width>0 && bounds.Height>0 ? size/Math.Max(bounds.Width,bounds.Height) : 1;
        var icon=new Avalonia.Controls.Shapes.Path { Data=geometry,Width=bounds.Width*scale,Height=bounds.Height*scale,Stretch=Stretch.Fill,StrokeThickness=1.6,StrokeLineCap=PenLineCap.Round,StrokeJoin=PenLineJoin.Round,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        icon.Bind(Avalonia.Controls.Shapes.Shape.StrokeProperty,new Binding("Foreground") { Source=owner });
        var box=new Grid { Width=size,Height=size,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        box.Classes.Add("iconBox"); box.Children.Add(icon); return box;
    }
    /// <summary>Shape tiles for the side panel (compact) or the hold flyout (larger touch targets, fixed column grid).</summary>
    public static Control Shapes(MainViewModel vm, Action? close=null, bool flyout=false)
    {
        int columns=flyout?5:4;
        double tileWidth=flyout?52:42, tileHeight=flyout?60:42, margin=flyout?2:0.5, iconSize=flyout?22:20, fontSize=flyout?10:8.5;
        var wrap=new WrapPanel { Orientation=Orientation.Horizontal, Width=columns*(tileWidth+margin*2) };
        for(int i=0;i<vm.Shapes.Length;i++)
        {
            int index=i; var button=new Button { Width=tileWidth,Height=tileHeight,Padding=new Thickness(0),Margin=new Thickness(margin) };
            ToolTip.SetTip(button,Localizer.T(vm.Shapes[i])); AutomationProperties.SetName(button,Localizer.T(vm.Shapes[i]));
            button.Classes.Set("chosen",vm.ShapeIndex==i);
            button.Content=new StackPanel { Spacing=flyout?4:3,HorizontalAlignment=HorizontalAlignment.Center,Children={Icon(ShapePaths[i],button,iconSize),new TextBlock { Text=vm.Shapes[i] switch { "Zaokrąglony prostokąt"=>Localizer.T("Zaokr."),"Prostokąt"=>Localizer.T("Prostok."),"Wielokąt"=>Localizer.T("Wielok."),"Sześciokąt"=>Localizer.T("6-kąt"),"Pięciokąt"=>Localizer.T("5-kąt"),"Błyskawica"=>Localizer.T("Piorun"),var name=>Localizer.T(name) }, FontSize=fontSize,HorizontalAlignment=HorizontalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=tileWidth-4 } } };
            button.Click+=(_,_)=>{ vm.ShapeIndex=index; vm.SelectedTool=vm.Tools.First(t=>t.Name=="Figury"); close?.Invoke(); };
            wrap.Children.Add(button);
        }
        if(!flyout) return wrap;
        var panel=new StackPanel { Spacing=10 };
        var header=new Grid { ColumnDefinitions=new ColumnDefinitions("*,Auto") };
        header.Children.Add(new TextBlock { Text=Localizer.T("Figura"),FontSize=15,FontWeight=FontWeight.SemiBold,VerticalAlignment=VerticalAlignment.Center });
        var count=new TextBlock { Text=Localizer.F("{0} kształtów",vm.Shapes.Length),FontSize=10.5,Opacity=.55,VerticalAlignment=VerticalAlignment.Center };
        Grid.SetColumn(count,1); header.Children.Add(count);
        panel.Children.Add(header);
        panel.Children.Add(wrap);
        return panel;
    }
    public static Control Brushes(MainViewModel vm,Action close)
    {
        var panel=new StackPanel { Spacing=12,Width=300 };
        var header=new Grid { ColumnDefinitions=new ColumnDefinitions("*,Auto") };
        var titles=new StackPanel { Spacing=1 };
        titles.Children.Add(new TextBlock { Text=Localizer.T("Pędzle"),FontSize=16,FontWeight=FontWeight.SemiBold });
        titles.Children.Add(new TextBlock { Text="Wybierz wariant rysowania",FontSize=11,Opacity=.6 });
        header.Children.Add(titles);
        var count=new TextBlock { Text=Localizer.T("9 wariantów"),FontSize=10.5,Opacity=.5,VerticalAlignment=VerticalAlignment.Center };
        Grid.SetColumn(count,1); header.Children.Add(count);
        panel.Children.Add(header);
        var grid=new WrapPanel { Orientation=Orientation.Horizontal,ItemWidth=98,ItemHeight=86 };
        foreach(var item in vm.Tools.Where(t=>t.Group=="Rysowanie" && t.Name!="Gumka"))
        {
            var button=new Button { Width=94,Height=82,IsEnabled=item.IsAvailable,Classes={"brushTile"} };
            button.Classes.Set("chosen",vm.ActiveBrush==item);
            AutomationProperties.SetName(button,Localizer.T(item.Name)); ToolTip.SetTip(button,item.Hint);
            var stack=new StackPanel { Spacing=5,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
            stack.Children.Add(Icon(item.Path,button,26));
            stack.Children.Add(new TextBlock { Text=Localizer.T(item.Name),FontSize=11,HorizontalAlignment=HorizontalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=90 });
            button.Content=stack;
            button.Click+=(_,_)=>{ vm.SelectedTool=item; close(); };
            grid.Children.Add(button);
        }
        panel.Children.Add(grid);
        panel.Children.Add(new Border { Height=1,Background=Resource("PopupEdgeBrush","#4D7FB8E8"),Margin=new Thickness(0,2) });
        panel.Children.Add(new TextBlock { Text=Localizer.T("Aktywny: ")+Localizer.T(vm.ActiveBrush.Name),FontSize=11,Opacity=.7,Margin=new Thickness(2,0) });
        return panel;
    }
    public static Flyout Show(Control target,MainViewModel vm,bool shapes)
    {
        var flyout=new Flyout { Placement=PlacementMode.RightEdgeAlignedTop };
        var content=new ScrollViewer
        {
            Content=shapes?Shapes(vm,flyout.Hide,true):Brushes(vm,flyout.Hide),
            MaxHeight=Math.Max(160,Math.Min(430,(TopLevel.GetTopLevel(target)?.Bounds.Height??600)*.72)),
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto
        };
        flyout.Content=Glass(content);
        flyout.ShowAt(target);
        return flyout;
    }
    public static Border Glass(Control content) => new()
    {
        Background=Resource("FlyoutBrush","#F21B2530"),
        BorderBrush=Resource("PopupEdgeBrush","#4D7FB8E8"),
        BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),Padding=new Thickness(14),
        Margin=new Thickness(12),
        BoxShadow=new BoxShadows(new BoxShadow { OffsetX=0,OffsetY=12,Blur=32,Spread=0,Color=Color.Parse("#70000000") }),
        Child=content
    };
    private static IBrush Resource(string key,string fallback)
        => Avalonia.Application.Current is { } app && app.TryGetResource(key,app.ActualThemeVariant,out var value) && value is IBrush brush
            ? brush : Brush.Parse(fallback);
}
public sealed class ShapePicker : ContentControl
{
    private MainViewModel? vm;
    public ShapePicker()
    {
        DataContextChanged+=(_,_)=>Attach(); AttachedToVisualTree+=(_,_)=>Attach(); DetachedFromVisualTree+=(_,_)=>Detach();
    }
    private void Detach() { if(vm is not null) vm.PropertyChanged-=Changed; vm=null; }
    private void Attach() { Detach(); vm=DataContext as MainViewModel; if(vm is not null) { vm.PropertyChanged+=Changed; Content=ToolPickers.Shapes(vm); } }
    private void Changed(object? sender,PropertyChangedEventArgs e) { if(e.PropertyName is nameof(MainViewModel.ShapeIndex) or nameof(MainViewModel.Language) or null or "" && vm is not null) Content=ToolPickers.Shapes(vm); }
}
internal sealed class HoldToolButton : Button
{
    protected override Type StyleKeyOverride => typeof(Button);
    private static readonly TimeSpan HoldDelay = TimeSpan.FromMilliseconds(350);
    private readonly DispatcherTimer timer=new() { Interval=HoldDelay };
    public Action? Hold;
    private bool held;
    private Point start;
    private double tolerance=8;
    public HoldToolButton() { timer.Tick+=(_,_)=>CompleteHold(); DetachedFromVisualTree+=(_,_)=>timer.Stop(); }
    private void CompleteHold() { timer.Stop(); held=true; Hold?.Invoke(); }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        held=false; start=e.GetPosition(this);
        bool touch=e.Pointer.Type==PointerType.Touch;
        bool primary=touch || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
        if(Hold is not null && primary)
        {
            tolerance=touch?24:8;
            // Keep a finger press from being taken over by the rail's scroll gesture before the hold delay elapses.
            if(touch) e.PreventGestureRecognition();
            timer.Stop(); timer.Start();
        }
        base.OnPointerPressed(e);
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if(timer.IsEnabled)
        {
            double dx=e.GetPosition(this).X-start.X, dy=e.GetPosition(this).Y-start.Y;
            if(dx*dx+dy*dy>tolerance*tolerance) timer.Stop();
        }
        base.OnPointerMoved(e);
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { timer.Stop(); base.OnPointerReleased(e); }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { timer.Stop(); base.OnPointerCaptureLost(e); }
    protected override void OnKeyDown(KeyEventArgs e) { held=false; if(Hold is not null && (e.Key==Key.F4 && e.KeyModifiers==KeyModifiers.None || e.Key==Key.Down && e.KeyModifiers.HasFlag(KeyModifiers.Alt))) { timer.Stop(); Hold(); e.Handled=true; return; } base.OnKeyDown(e); }
    protected override void OnClick() { if(held) { held=false; return; } base.OnClick(); }
}
public sealed class ToolRail : ScrollViewer
{
    private MainViewModel? vm;
    private readonly StackPanel panel=new() { Spacing=0 };
    public Control? Header { get; set; }
    public ToolRail()
    {
        Content=panel; HorizontalContentAlignment=HorizontalAlignment.Stretch; HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
        DataContextChanged+=(_,_)=>Attach(); AttachedToVisualTree+=(_,_)=>Attach(); DetachedFromVisualTree+=(_,_)=>Detach();
        SizeChanged+=(_,_)=>Build();
    }
    private void Detach() { if(vm is not null) vm.PropertyChanged-=Changed; vm=null; }
    private void Attach() { Detach(); vm=DataContext as MainViewModel; if(vm is not null) { vm.PropertyChanged+=Changed; Build(); } }
    private void Changed(object? sender,PropertyChangedEventArgs e) { if(e.PropertyName is nameof(MainViewModel.SelectedTool) or nameof(MainViewModel.ActiveBrush) or nameof(MainViewModel.ShapeIndex) or nameof(MainViewModel.Language) or null or "") Build(); }
    private void Build()
    {
        if(vm is null) return;
        panel.Children.Clear(); bool compact=Width<100;
        if(Header is not null)
        {
            Header.HorizontalAlignment=HorizontalAlignment.Stretch; Header.Width=double.NaN;
            if(Header is Grid header)
            {
                if(header.Children.OfType<TextBlock>().FirstOrDefault() is { } title) title.IsVisible=!compact;
                if(header.Children.OfType<Button>().FirstOrDefault() is { } toggle) toggle.HorizontalAlignment=compact?HorizontalAlignment.Center:HorizontalAlignment.Right;
            }
            panel.Children.Add(Header);
        }
        Add(vm.ActiveBrush);
        Add(vm.Tools.First(t=>t.Name=="Gumka"));
        foreach(var item in vm.Tools.Where(t=>t.Group!="Rysowanie")) Add(item);

        void Add(ToolDescriptor item)
        {
            bool shapes=item.Name=="Figury",group=shapes||item==vm.ActiveBrush;
            var row=new Grid();
            var main=new HoldToolButton { Padding=compact?new Thickness(0):new Thickness(10,8),HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Stretch,MinHeight=44,Height=44,Tag=item.Name };
            var label=Localizer.T(shapes?vm.Shapes[vm.ShapeIndex]:item.Name);
            AutomationProperties.SetName(main,label); ToolTip.SetTip(main,group?label+Localizer.T(" · przytrzymaj, aby wybrać wariant (klawiatura: Alt+↓)"):label);
            main.Classes.Add("railItem"); if(compact) main.Classes.Add("railCompact"); main.Classes.Set("chosen",vm.SelectedTool==item);
            var body=new StackPanel { Orientation=Orientation.Horizontal,Spacing=12,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=compact?HorizontalAlignment.Center:HorizontalAlignment.Left };
            body.Children.Add(ToolPickers.Icon(shapes?ToolPickers.ShapePaths[vm.ShapeIndex]:item.Path,main,compact?20:22));
            if(!compact) body.Children.Add(new TextBlock { Text=label,VerticalAlignment=VerticalAlignment.Center,MaxWidth=110,TextTrimming=TextTrimming.CharacterEllipsis });
            var face=new Grid(); face.Children.Add(body);
            Control? indicator=null;
            if(group)
            {
                double size=compact?5:6;
                indicator=new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse("M0,10 L10,10 L10,0 Z"),Width=size,Height=size,Stretch=Stretch.Fill,
                    Fill=vm.SelectedTool==item?Avalonia.Media.Brushes.White:Avalonia.Media.Brush.Parse("#399CFF"),Opacity=vm.SelectedTool==item?1:.65,
                    HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false,Margin=new Thickness(0,0,compact?4:5,compact?4:9) };
            }
            main.Content=face;
            main.Click+=(_,_)=>{ vm.SelectedTool=item; panel.Children.OfType<Grid>().SelectMany(g=>g.Children).OfType<HoldToolButton>().FirstOrDefault(b=>Equals(b.Tag,item.Name))?.Focus(); };
            if(group) main.Hold=()=>ToolPickers.Show(main,vm,shapes);
            row.Children.Add(main);
            if(indicator is not null) row.Children.Add(indicator);
            panel.Children.Add(row);
        }
    }
}








