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
namespace Paintly.Views;
public static class ToolPickers
{
    public static string[] ShapePaths { get; } = ShapeCatalog.Items.Select(s=>s.IconPath).ToArray();
    public static Control Icon(string data,Control owner,double size=24)
    {
        var icon=new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse(data),Width=size,Height=size,Stretch=Stretch.Uniform,StrokeThickness=1.7,VerticalAlignment=VerticalAlignment.Center };
        icon.Bind(Avalonia.Controls.Shapes.Shape.StrokeProperty,new Binding("Foreground") { Source=owner }); return icon;
    }
    public static Control Shapes(MainViewModel vm,Action? close=null)
    {
        var wrap=new WrapPanel { Width=216,Orientation=Orientation.Horizontal };
        for(int i=0;i<vm.Shapes.Length;i++)
        {
            int index=i; var button=new Button { Width=52,Height=66,Padding=new Thickness(4),Margin=new Thickness(1) };
            ToolTip.SetTip(button,vm.Shapes[i]); AutomationProperties.SetName(button,vm.Shapes[i]);
            button.Classes.Set("chosen",vm.ShapeIndex==i);
            button.Content=new StackPanel { Spacing=6,HorizontalAlignment=HorizontalAlignment.Center,Children={Icon(ShapePaths[i],button),new TextBlock { Text=vm.Shapes[i] switch { "Zaokrąglony prostokąt"=>"Zaokrągl.","Prostokąt"=>"Prostokąt","Sześciokąt"=>"6-kąt","Pięciokąt"=>"5-kąt","Błyskawica"=>"Piorun",var name=>name }, FontSize=10,HorizontalAlignment=HorizontalAlignment.Center } } };
            button.Click+=(_,_)=>{ vm.ShapeIndex=index; vm.SelectedTool=vm.Tools.First(t=>t.Name=="Figury"); close?.Invoke(); };
            wrap.Children.Add(button);
        }
        return wrap;
    }
    public static Control Brushes(MainViewModel vm,Action close)
    {
        var panel=new StackPanel { Spacing=4,Width=228 };
        panel.Children.Add(new TextBlock { Text="Narzędzia rysowania",FontWeight=FontWeight.SemiBold,Margin=new Thickness(8) });
        foreach(var item in vm.Tools.Where(t=>t.Group=="Rysowanie" && t.Name!="Gumka"))
        {
            var button=new Button { HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Left,IsEnabled=item.IsAvailable };
            AutomationProperties.SetName(button,item.Name); ToolTip.SetTip(button,item.Hint);
            button.Content=new StackPanel { Orientation=Orientation.Horizontal,Spacing=12,Children={Icon(item.Path,button),new TextBlock { Text=item.Name,VerticalAlignment=VerticalAlignment.Center }} };
            button.Click+=(_,_)=>{ vm.SelectedTool=item; close(); }; panel.Children.Add(button);
        }
        return panel;
    }
    public static void Show(Control target,MainViewModel vm,bool shapes)
    {
        var flyout=new Flyout { Placement=PlacementMode.RightEdgeAlignedTop };
        flyout.Content=new ScrollViewer { Content=shapes?Shapes(vm,flyout.Hide):Brushes(vm,flyout.Hide),MaxHeight=Math.Max(160,Math.Min(420,(TopLevel.GetTopLevel(target)?.Bounds.Height??600)*.75)),HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
        flyout.ShowAt(target);
    }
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
    private void Changed(object? sender,PropertyChangedEventArgs e) { if(e.PropertyName==nameof(MainViewModel.ShapeIndex) && vm is not null) Content=ToolPickers.Shapes(vm); }
}
internal sealed class HoldToolButton : Button
{
    protected override Type StyleKeyOverride => typeof(Button);
    private readonly DispatcherTimer timer=new() { Interval=TimeSpan.FromMilliseconds(550) };
    public Action? Hold;
    private bool held;
    private Point start;
    public HoldToolButton() { timer.Tick+=(_,_)=>{ timer.Stop(); held=true; Hold?.Invoke(); }; DetachedFromVisualTree+=(_,_)=>timer.Stop(); }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { held=false; start=e.GetPosition(this); if(Hold is not null && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) timer.Start(); base.OnPointerPressed(e); }
    protected override void OnPointerMoved(PointerEventArgs e) { if(Math.Pow(e.GetPosition(this).X-start.X,2)+Math.Pow(e.GetPosition(this).Y-start.Y,2)>64) timer.Stop(); base.OnPointerMoved(e); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { timer.Stop(); base.OnPointerReleased(e); }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { timer.Stop(); base.OnPointerCaptureLost(e); }
    protected override void OnKeyDown(KeyEventArgs e) { held=false; if(Hold is not null && (e.Key==Key.F4 && e.KeyModifiers==KeyModifiers.None || e.Key==Key.Down && e.KeyModifiers.HasFlag(KeyModifiers.Alt))) { timer.Stop(); Hold(); e.Handled=true; return; } base.OnKeyDown(e); }
    protected override void OnClick() { if(held) { held=false; return; } base.OnClick(); }
}
public sealed class ToolRail : ScrollViewer
{
    private MainViewModel? vm;
    private readonly StackPanel panel=new() { Spacing=5 };
    public ToolRail()
    {
        Content=panel; HorizontalContentAlignment=HorizontalAlignment.Left; HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
        DataContextChanged+=(_,_)=>Attach(); AttachedToVisualTree+=(_,_)=>Attach(); DetachedFromVisualTree+=(_,_)=>Detach();
        SizeChanged+=(_,_)=>Build();
    }
    private void Detach() { if(vm is not null) vm.PropertyChanged-=Changed; vm=null; }
    private void Attach() { Detach(); vm=DataContext as MainViewModel; if(vm is not null) { vm.PropertyChanged+=Changed; Build(); } }
    private void Changed(object? sender,PropertyChangedEventArgs e) { if(e.PropertyName is nameof(MainViewModel.SelectedTool) or nameof(MainViewModel.ActiveBrush) or nameof(MainViewModel.ShapeIndex)) Build(); }
    private void Build()
    {
        if(vm is null) return;
        panel.Children.Clear(); bool compact=Width<100;
        var visible=new[]{vm.ActiveBrush}.Concat(vm.Tools.Where(t=>t.Group!="Rysowanie" || t.Name=="Gumka"));
        foreach(var item in visible)
        {
            bool shapes=item.Name=="Figury",group=shapes||item==vm.ActiveBrush;
            var row=new Grid { Width=compact?44:Width };
            var main=new HoldToolButton { Padding=new Thickness(compact?10:10,8),HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,HorizontalAlignment=HorizontalAlignment.Stretch,MinHeight=44,Height=44,Tag=item.Name };
            var label=shapes?vm.Shapes[vm.ShapeIndex]:item.Name;
            AutomationProperties.SetName(main,label); ToolTip.SetTip(main,group?label+" · przytrzymaj, aby wybrać wariant (klawiatura: Alt+↓)":label);
            main.Classes.Set("chosen",vm.SelectedTool==item);
            var body=new StackPanel { Orientation=Orientation.Horizontal,Spacing=12 };
            body.Children.Add(ToolPickers.Icon(shapes?ToolPickers.ShapePaths[vm.ShapeIndex]:item.Path,main,compact?20:24));
            if(!compact) body.Children.Add(new TextBlock { Text=label,VerticalAlignment=VerticalAlignment.Center,MaxWidth=110,TextTrimming=TextTrimming.CharacterEllipsis });
            var face=new Grid(); face.Children.Add(body);
            if(group)
            {
                var indicator=new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse("M0,0 L6,0 6,6 Z"),Width=6,Height=6,Stretch=Stretch.Fill,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false,Margin=new Thickness(0,0,1,1) };
                indicator.Bind(Avalonia.Controls.Shapes.Shape.FillProperty,new Binding("Foreground") { Source=main }); face.Children.Add(indicator);
            }
            main.Content=face;
            main.Click+=(_,_)=>{ vm.SelectedTool=item; panel.Children.OfType<Grid>().SelectMany(g=>g.Children).OfType<HoldToolButton>().FirstOrDefault(b=>Equals(b.Tag,item.Name))?.Focus(); };
            if(group)
            {
                main.Hold=()=>ToolPickers.Show(main,vm,shapes);

            }
            row.Children.Add(main); panel.Children.Add(row);
        }
    }
}








