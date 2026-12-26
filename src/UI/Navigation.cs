using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static System.Windows.HorizontalAlignment;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    static readonly string[] Tabs=["首页","我的设备","高级调校","主题设置"];
    void Render(){
        updates.Clear();modeUpdates.Clear();
        ApplyPalette();
        if(editing){Content=Editor();foreach(var update in updates)update();return;}
        var dock=new DockPanel{Background=dark&&page==1?new LinearGradientBrush(Color.FromRgb(22,26,33),Color.FromRgb(17,19,23),90):dark?new LinearGradientBrush(Color.FromRgb(4,5,7),Color.FromRgb(10,12,16),90):bg};
        var nav=new StackPanel();
        if(dark){
            nav.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(Emblem),Fill=new LinearGradientBrush(Colors.White,Color.FromRgb(132,158,207),90),Stretch=System.Windows.Media.Stretch.Fill,Width=36,Height=34,Margin=new Thickness(0,18,0,31)});
        }else{
            var logo=new Border{Width=32,Height=32,CornerRadius=new CornerRadius(8),Background=accent,Child=Symbol("",18,onAccent)};
            var brand=Row((42,logo),(-1,T("Legion Zone Lite",15,ink,true)));brand.Margin=new Thickness(2,14,0,26);
            nav.Children.Add(brand);
        }
        string[] glyphs=["\uE80F","\uE7F8","\uE9E9","\uE713"];
        for(int i=0;i<Tabs.Length;i++){
            int n=i;var button=Btn(Tabs[n],()=>{extremeDetails=false;page=n;Render();},page==i);
            button.Width=dark?56:178;
            if(dark){
                var icon=T(glyphs[i],21,page==i?Brushes.White:muted);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.HorizontalAlignment=Center;
                button.Content=icon;icon.FontSize=24;System.Windows.Automation.AutomationProperties.SetName(button,Tabs[i]);
                button.ToolTip=Tabs[i];button.Height=56;button.Margin=new Thickness(6,6,6,12);
                button.Background=page==i?new LinearGradientBrush(Color.FromRgb(34,40,49),Color.FromRgb(35,57,99),90):Brushes.Transparent;
            }else{
                var mark=new Border{Width=3,Height=17,CornerRadius=new CornerRadius(2),Background=page==i?accent:Brushes.Transparent};
                var item=Row((4,mark),(42,Symbol(glyphs[i],16)),(-1,T(Tabs[i],14,ink,page==i)));item.Width=178;
                button.Content=item;button.Height=39;button.Margin=new Thickness(0,2,0,2);
                button.Background=page==i?panel:Brushes.Transparent;
                System.Windows.Automation.AutomationProperties.SetName(button,Tabs[i]);
            }
            nav.Children.Add(button);
        }
        var bar=new Border{Child=nav,Background=sidebar,BorderBrush=edge,BorderThickness=new Thickness(0,0,1,0),Padding=new Thickness(dark?5:10)};DockPanel.SetDock(bar,Dock.Left);dock.Children.Add(bar);
        var body=new StackPanel{Margin=new Thickness(20,22,20,24)};
        var title=T(page==0?info.Model:dark&&page==1?"硬件详情":page==2?"我的自定义模式":Tabs[page],26,ink,true);title.Margin=new Thickness(8,0,0,12);
        if(!dark){
            var toggle=Btn("",()=>SetFluentDark(!fluentDark));toggle.Content=Symbol(fluentDark?"":"",16);
            toggle.ToolTip=fluentDark?"切换到浅色模式":"切换到深色模式";toggle.Background=panel;
            System.Windows.Automation.AutomationProperties.SetName(toggle,(string)toggle.ToolTip);
            body.Children.Add(Row((-1,title),(42,toggle)));
        }else if(page!=0)body.Children.Add(Row((-1,title),(156,Btn("主题 · 暗黑电竞",()=>{extremeDetails=false;page=3;Render();}))));
        body.Children.Add(page switch{0=>Dashboard(),1=>Devices(),2=>Tuning(),_=>Themes()});
        dock.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});Content=dock;
        foreach(var update in updates)update();
    }
}
