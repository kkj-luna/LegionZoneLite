using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    enum Kind { Default, Boost, Local, Create }
    sealed record Choice(Kind Type,string Label);
    List<Choice> Choices(){
        var list=new List<Choice>{new(Kind.Default,"默认自定义")};
        if(initialized&&machine.Bios.ExtremeDefaults.Count>0)list.Add(new(Kind.Boost,"超能模式"));
        foreach(var name in ProfileStore.Load().Keys)list.Add(new(Kind.Local,name));
        return list;
    }
    void ShowChoices(Button anchor){
        var menu=new ContextMenu{PlacementTarget=anchor,Placement=PlacementMode.Bottom,MinWidth=228,Background=panel,Foreground=ink,BorderBrush=edge};
        if(!dark){
            menu.Resources[SystemColors.MenuBrushKey]=panel;menu.Resources[SystemColors.MenuTextBrushKey]=ink;
            menu.Resources[SystemColors.HighlightBrushKey]=track;menu.Resources[SystemColors.HighlightTextBrushKey]=ink;
        }
        void Add(string text,Action click,bool active=false){
            var item=new MenuItem{IsChecked=active,Foreground=ink,Header=text,Padding=new Thickness(12,8,12,8),FontSize=15};
            item.Click+=(_,_)=>click();menu.Items.Add(item);
        }
        try{
            foreach(var choice in Choices())Add((choice.Type==Kind.Local?"我的方案  ·  ":"内置  ·  ")+choice.Label,()=>_=ApplyChoice(choice),choice.Type==Kind.Boost&&Displayed(Mode)==Extreme);
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"无法读取方案");return;}
        menu.Items.Add(new Separator());Add("管理 / 新建方案  ›",()=>{extremeDetails=false;page=2;Render();});menu.IsOpen=true;
    }
    async Task ApplyChoice(Choice choice){
        if(changing)return;
        if(!initialized||!Target||!Admin||Displayed(Mode) is not int old){MessageBox.Show(this,"请使用管理员权限运行并等待本机模式识别完成。");return;}
        if(!Native.Ac()){MessageBox.Show(this,"请接入原装电源适配器后再应用。");return;}
        if(choice.Type==Kind.Boost){
            if(!machine.Bios.HasExtreme){MessageBox.Show(this,"超能参数表不完整，仅可查看。");return;}
            if(old==Extreme){MessageBox.Show(this,"当前已是超能模式。");return;}
            await Write("将切换到官方超能模式。请确认使用原装适配器，温度、功耗和噪声可能增加。",()=>machine.Bios.Change(Mode,old,Extreme));return;
        }
        if(ranges.Count==0||editing)return;
        try{
            if(choice.Type==Kind.Local)LoadProfile(choice.Label);else Defaults();
        }catch(Exception e){MessageBox.Show(this,e.Message,"未应用方案");return;}
        if(draft.TryGetValue(0x0102FF00,out var sustained)&&draft.TryGetValue(0x0101FF00,out var boost)&&sustained>boost ||
           draft.TryGetValue(0x0106FF00,out sustained)&&draft.TryGetValue(0x0101FF01,out boost)&&sustained>boost){
            MessageBox.Show(this,"长期功耗不能超过对应短期限制，请先编辑方案。");return;
        }
        if(old!=255){
            bool switched=false;
            await Write($"先切换到自定义模式，再核对「{choice.Label}」的参数。\n切换会启用固件上次保存的设置。取消后续写入仍会保持自定义模式。",()=>{machine.Bios.Change(Mode,old,255);switched=true;});
            if(!switched)return;
        }
        await ApplyDraft(choice.Label);
    }
    UIElement ProfileGallery(){
        var cards=new WrapPanel();
        var body=Stack(Row((104,Btn("‹  首页",()=>{page=0;Render();})),(-1,T("   查看或编辑不会更改设备，应用前会要求确认。",14,muted))),Gap(cards,18));
        try{
            var choices=Choices();choices.Add(new(Kind.Create,"创建自定义模式"));
            int number=0;
            foreach(var item in choices){
                bool extreme=item.Type==Kind.Boost,create=item.Type==Kind.Create,local=item.Type==Kind.Local;
                void Open(){if(extreme){extremeDetails=true;Render();}else OpenProfile(local?item.Label:null,!create&&!local);}
                if(!dark){
                    var icon=Symbol(create?"\uE710":extreme?"\uE945":local?"\uE70F":"\uE9E9",20,accent);
                    var labelText=T(create?"新建方案":extreme?"官方推荐":local?"我的方案":"固件预设",13,muted);
                    if(extreme){
                        void SyncLabel()=>labelText.Text=Displayed(Mode)==Extreme?"正在使用":"官方推荐";
                        modeUpdates.Add(SyncLabel);updates.Add(SyncLabel);
                    }
                    var titleText=T(item.Label,17,ink,true);titleText.ToolTip=item.Label;
                    var header=Row((32,icon),(-1,labelText));
                    if(local)header=Row((-1,header),(60,Btn("删除",()=>RemoveProfile(item.Label))));
                    header.Height=40;
                    FrameworkElement actions=create?Btn("新建",Open,true):Row((-1,Btn(extreme?"查看":local?"编辑":"从预设创建",Open)),(-1,Btn("应用",()=>_=ApplyChoice(item),true)));
                    var card=Card(Stack(header,Gap(titleText,10),Gap(actions,20)),14);
                    card.Width=276;card.IsEnabled=extreme||ranges.Count>0;cards.Children.Add(card);continue;
                }
                var cover=Btn("",Open);cover.Margin=new Thickness(0);cover.Height=create?332:288;
                cover.Background=CoverArt(item.Type,++number);
                var caption=T(item.Label,extreme?24:17,Brushes.White,true);caption.ToolTip=item.Label;
                var content=new Grid{Width=202,Height=cover.Height};
                var label=T(extreme?"官方推荐":local?"我的方案":"固件预设",13,Hex("D1DDF0"),true);
                label.Margin=new Thickness(15);label.VerticalAlignment=VerticalAlignment.Top;
                if(!create)content.Children.Add(label);
                var title=Stack(caption);title.Margin=new Thickness(15);title.VerticalAlignment=create||extreme?VerticalAlignment.Center:VerticalAlignment.Bottom;
                if(create||extreme)caption.HorizontalAlignment=HorizontalAlignment.Center;
                if(create){var plus=T("＋",46,Brushes.White);plus.HorizontalAlignment=HorizontalAlignment.Center;title.Children.Insert(0,plus);}
                if(extreme){
                    var state=Gap(T("",13,Hex("BED3FF")),9);state.HorizontalAlignment=HorizontalAlignment.Center;
                    void Sync()=>state.Text=Displayed(Mode)==Extreme?"正在使用":"E X T R E M E";
                    updates.Add(Sync);modeUpdates.Add(Sync);title.Children.Add(state);
                }
                content.Children.Add(title);cover.Content=content;cover.ToolTip=item.Label;
                var stack=Stack(cover);
                if(!create){
                    var view=Btn(extreme?"查看":local?"编辑":"从预设创建",Open);
                    var apply=Btn("应用",()=>_=ApplyChoice(item),true);
                    foreach(var b in new[]{view,apply}){b.Margin=new Thickness(0);b.Height=44;}
                    stack.Children.Add(Row((-1,view),(-1,apply)));
                }
                var layer=new Grid();layer.Children.Add(stack);
                if(local){var del=Btn("删除",()=>RemoveProfile(item.Label));del.Width=52;del.Height=28;del.VerticalAlignment=VerticalAlignment.Top;del.HorizontalAlignment=HorizontalAlignment.Right;del.Margin=new Thickness(10);layer.Children.Add(del);}
                var frame=new Border{Width=204,Child=layer,BorderBrush=edge,BorderThickness=new Thickness(1),Margin=new Thickness(7,4,20,20)};
                frame.MouseEnter+=(_,_)=>frame.BorderBrush=accent;frame.MouseLeave+=(_,_)=>frame.BorderBrush=edge;
                frame.IsEnabled=extreme||ranges.Count>0;cards.Children.Add(frame);
            }
        }catch(Exception ex){body.Children.Add(T("读取方案失败："+ex.Message,14,muted));}
        if(ranges.Count==0)body.Children.Add(T(initialized?"未读到本机参数表。":"正在读取固件参数…",14,muted));
        body.Children.Add(PerformanceModes());return body;
    }
    static Brush CoverArt(Kind kind,int seed){
        var group=new DrawingGroup{ClipGeometry=new RectangleGeometry(new Rect(0,0,202,332))};
        using(var dc=group.Open()){
            var top=kind switch{Kind.Boost=>"0B1D53",Kind.Local=>"283962",Kind.Create=>"3C4351",_=>"292F3D"};
            dc.DrawRectangle(new LinearGradientBrush(((SolidColorBrush)Hex(top)).Color,Color.FromRgb(9,12,18),90),null,new Rect(0,0,202,332));
            if(kind==Kind.Boost){
                var random=new Random(42);var origin=new Point(101,165);
                for(int i=0;i<260;i++){
                    double a=random.NextDouble()*Math.PI*2,r=55+random.NextDouble()*149;
                    Point At(double length)=>origin+new Vector(Math.Cos(a)*length,Math.Sin(a)*length);
                    var c=Color.FromArgb((byte)random.Next(50,220),(byte)random.Next(45,125),(byte)random.Next(75,190),255);
                    dc.DrawLine(new Pen(new SolidColorBrush(c),random.NextDouble()*1.5+.4),At(r),At(r+random.Next(10,65)));
                }
            }else{
                var pen=new Pen(new SolidColorBrush(Color.FromArgb(16,174,201,255)),13);
                for(int i=0;i<4;i++){
                    double y=40+i*31+(seed%3)*6;
                    dc.DrawLine(pen,new Point(-10,y),new Point(101,y+65));dc.DrawLine(pen,new Point(101,y+65),new Point(212,y));
                }
            }
        }
        var brush=new DrawingBrush(group){Stretch=Stretch.Fill};brush.Freeze();return brush;
    }
}
