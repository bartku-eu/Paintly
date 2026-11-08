using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Paintly.Views;

/// <summary>Shared icon/label alignment for editor actions and dialogs.</summary>
public sealed class IconButton : Button
{
    protected override Type StyleKeyOverride => typeof(Button);
    public static readonly StyledProperty<string> LabelProperty=AvaloniaProperty.Register<IconButton,string>(nameof(Label),"");
    public static readonly StyledProperty<string> GlyphProperty=AvaloniaProperty.Register<IconButton,string>(nameof(Glyph),"");
    public string Label { get=>GetValue(LabelProperty); set=>SetValue(LabelProperty,value); }
    public string Glyph { get=>GetValue(GlyphProperty); set=>SetValue(GlyphProperty,value); }
    private readonly TextBlock label=new() { VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap };
    private readonly Avalonia.Controls.Shapes.Path icon=new() { Width=17,Height=17,Stretch=Stretch.Uniform,StrokeThickness=1.65,VerticalAlignment=VerticalAlignment.Center,StrokeLineCap=PenLineCap.Round,StrokeJoin=PenLineJoin.Round };
    public IconButton()
    {
        icon.Bind(Avalonia.Controls.Shapes.Shape.StrokeProperty,new Avalonia.Data.Binding(nameof(Foreground)) { Source=this });
        Content=new StackPanel { Orientation=Orientation.Horizontal,Spacing=9,VerticalAlignment=VerticalAlignment.Center,Children={icon,label} };
    }
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if(change.Property==LabelProperty) { label.Text=Label; Avalonia.Automation.AutomationProperties.SetName(this,Label); }
        if(change.Property==GlyphProperty) { icon.Data=string.IsNullOrEmpty(Glyph)?null:Geometry.Parse(Glyph); icon.IsVisible=!string.IsNullOrEmpty(Glyph); }
    }
}
