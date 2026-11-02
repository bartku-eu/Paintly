using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
namespace Paintly.Views;
/// <summary>App-owned dialogs share the main window's integrated chrome.</summary>
public sealed class ChromeDialog : Window
{
    private static Avalonia.Media.Imaging.Bitmap LoadLogo()
    {
        using var stream=Avalonia.Platform.AssetLoader.Open(new Uri("avares://Paintly/Assets/logo.png"));
        return new Avalonia.Media.Imaging.Bitmap(stream);
    }
    public ChromeDialog(Window owner,string caption,Control body,double width,double height)
    {
        Title="Paintly · "+caption; Width=width; Height=height;
        Background=owner.Background; Icon=owner.Icon;
        CanResize=false; WindowStartupLocation=WindowStartupLocation.CenterOwner;
        WindowDecorations=WindowDecorations.BorderOnly; ExtendClientAreaToDecorationsHint=true;
        var root=new Grid { RowDefinitions=new RowDefinitions("44,*") };
        var header=new Border { Background=Background,BorderBrush=Brush.Parse("#35657180"),BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(10,0,6,0) };
        WindowDecorationProperties.SetElementRole(header,WindowDecorationsElementRole.TitleBar);
        var bar=new Grid { ColumnDefinitions=new ColumnDefinitions("Auto,*,Auto") };
        var logo=new Image { Width=25,Height=25,Source=LoadLogo(),Margin=new Thickness(0,0,8,0) };
        var label=new TextBlock { Text=caption,FontWeight=FontWeight.SemiBold,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis }; Grid.SetColumn(label,1);
        var close=new Button { Width=34,Height=32,MinHeight=32,Padding=new Thickness(0),Background=Avalonia.Media.Brushes.Transparent,BorderThickness=new Thickness(0),VerticalAlignment=VerticalAlignment.Center };
        close.Content=new Avalonia.Controls.Shapes.Path { Data=Geometry.Parse("M4,4 L16,16 M16,4 L4,16"),Stroke=Brush.Parse("#EC9199"),StrokeThickness=1.7,Width=16,Height=16,Stretch=Stretch.Uniform };
        AutomationProperties.SetName(close,"Zamknij"); ToolTip.SetTip(close,"Zamknij"); WindowDecorationProperties.SetElementRole(close,WindowDecorationsElementRole.User);
        close.Click+=(_,_)=>Close(); Grid.SetColumn(close,2);
        bar.Children.Add(logo); bar.Children.Add(label); bar.Children.Add(close); header.Child=bar;
        root.Children.Add(header); Grid.SetRow(body,1); root.Children.Add(body); Content=root;
        Closed+=(_,_)=> (logo.Source as IDisposable)?.Dispose();
    }
}

