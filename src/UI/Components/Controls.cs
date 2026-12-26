using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static System.Windows.HorizontalAlignment;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    TextBlock T(string s,double size=16,Brush? color=null,bool bold=false)=>new(){Text=s,FontSize=size,Foreground=color??ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    static StackPanel Stack(params UIElement[] items){var p=new StackPanel();foreach(var i in items)p.Children.Add(i);return p;}
    static Grid Row(params (double width,UIElement element)[] items){
        var g=new Grid();foreach(var (w,e) in items){g.ColumnDefinitions.Add(new(){Width=w>0?new GridLength(w):new GridLength(-w,GridUnitType.Star)});Grid.SetColumn(e,g.Children.Count);g.Children.Add(e);}return g;
    }
    Border Card(UIElement child,int pad=20)=>new(){Background=panel,BorderBrush=edge,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(dark?12:8),Margin=new Thickness(dark?7:5),Padding=new Thickness(pad),Child=child};
    static TItem Gap<TItem>(TItem item,int y=12) where TItem:FrameworkElement{item.Margin=new Thickness(0,y,0,0);return item;}
    Button Btn(string text,Action action,bool active=false){
        var b=new Button{Content=text,Height=dark?43:34,Margin=new Thickness(dark?4:3),FontSize=dark?15:14,Cursor=System.Windows.Input.Cursors.Hand,Foreground=active?onAccent:ink,Background=active?accent:track,BorderThickness=new Thickness(0)};
        var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(dark?8:5));frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(BackgroundProperty));
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(HorizontalAlignmentProperty,Center);presenter.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);frame.AppendChild(presenter);
        var template=new ControlTemplate(typeof(Button)){VisualTree=frame};
        if(dark){b.MouseEnter+=(_,_)=>b.Opacity=.76;b.MouseLeave+=(_,_)=>b.Opacity=1;}
        else{
            foreach(var (property,opacity) in new[]{(IsMouseOverProperty,.86),(Button.IsPressedProperty,.7),(IsKeyboardFocusedProperty,.85)}){
                var trigger=new Trigger{Property=property,Value=true};
                trigger.Setters.Add(new Setter(OpacityProperty,opacity));template.Triggers.Add(trigger);
            }
        }
        b.Template=template;b.Click+=(_,_)=>action();return b;
    }
    TextBlock Symbol(string glyph, double size=16,Brush? color=null){
        var icon=T(glyph,size,color);icon.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        icon.HorizontalAlignment=Center;return icon;
    }
    TextBlock Live(Func<string> get,bool wrap=false){
        var text=T(get(),15,muted);
        if(wrap)text.TextWrapping=TextWrapping.Wrap;
        updates.Add(()=>text.Text=get());return text;
    }
}
