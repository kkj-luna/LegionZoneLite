using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    // dark selects the Cockpit layout, not the Fluent color preference.
    bool fluentDark;
    Brush bg=null!,panel=null!,edge=null!,ink=null!,muted=null!,accent=null!,track=null!,onAccent=null!,sidebar=null!;
    static Brush Hex(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+s));
    void ApplyPalette(){
        Brush ColorFor(string cockpit,string light,string night)=>Hex(dark?cockpit:fluentDark?night:light);
        bg=ColorFor("101115","F5F6F8","202020");
        panel=ColorFor("1C1E24","FFFFFF","2B2B2B");
        edge=ColorFor("303239","E2E4E8","414141");
        ink=ColorFor("F5F6FA","1B1B1B","FAFAFA");
        muted=ColorFor("A6A9B4","575D65","C5C5C5");
        accent=ColorFor("3469ED","0067B0","76B9ED");
        track=ColorFor("282B32","EFF1F4","393939");
        onAccent=dark||!fluentDark?Brushes.White:Hex("082238");
        sidebar=ColorFor("13161B","EDF0F5","1B1B1B");
        Background=bg;
    }
    UIElement Themes(){
        UIElement Choice(bool cockpit){
            bool selected=cockpit==dark;
            var card=Card(Stack(T(cockpit?"暗黑电竞":"现代简约",20,ink,true),
                Gap(T(cockpit?"LgionZone拯救者风格":"趋势图与快捷控制",14,muted),6),
                Gap(Btn(selected?"当前主题":"应用主题",()=>Select(cockpit),selected),20)),20);
            if(selected)card.BorderBrush=accent;return card;
        }
        var choices=Row((-1,Choice(true)),(-1,Choice(false)));
        var body=Stack(T("  切换后立即生效，下次启动会保留选择。",14,muted),Gap(choices,16));
        if(!dark){
            var label=Stack(T("颜色模式",15,ink,true),Gap(T("仅用于现代简约主题",13,muted),4));
            body.Children.Add(Card(Row((36,Symbol("\uE790",19)),(-1,label),(96,Btn("浅色",()=>SetFluentDark(false),!fluentDark)),(96,Btn("深色",()=>SetFluentDark(true),fluentDark))),16));
        }
        return body;
    }
    void SetFluentDark(bool enabled){
        fluentDark=enabled;Render();
        try{AppSettings.SaveFluentDark(enabled);}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){MessageBox.Show("颜色已切换，但无法保存到本地。",Title);}
    }
    void Select(bool cockpit){
        dark=cockpit;Render();
        try{AppSettings.SaveTheme(dark);}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){MessageBox.Show("主题已切换，但无法保存到本地。",Title);}
    }
}
