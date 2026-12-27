using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    UIElement FluentSwitch(string label,Button control,Func<bool?> read,Func<string> description){
        var thumb=new Border{Width=12,Height=12,CornerRadius=new CornerRadius(6)};
        var rail=new Border{Width=42,Height=22,CornerRadius=new CornerRadius(11),Padding=new Thickness(4,0,4,0),BorderThickness=new Thickness(1),Child=thumb};
        control.Content=rail;control.Background=System.Windows.Media.Brushes.Transparent;control.Margin=new Thickness(0);
        System.Windows.Automation.AutomationProperties.SetName(control,label);
        var state=T("",13,muted);var hint=T("",12,muted);
        var box=Card(Row((-1,Stack(T(label,14,ink,true),Gap(hint,6))),(51,state),(48,control)),16);
        box.MinHeight=92;
        updates.Add(()=>{
            var current=read();bool on=current==true;
            control.IsEnabled=current.HasValue;rail.Opacity=control.IsEnabled?1:.45;
            rail.Background=on?accent:track;rail.BorderBrush=on?accent:muted;
            thumb.Background=on?onAccent:muted;thumb.HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;
            state.Text=current.HasValue?(on?"已开启":"已关闭"):"不可用";
            hint.Text=description();box.ToolTip=hint.Text;
            System.Windows.Automation.AutomationProperties.SetItemStatus(control,state.Text);
        });
        return box;
    }
    UIElement Setting(string label,int key,params (int Id,string Text)[] options){
        if(options.Length==2&&options.Any(o=>o.Text=="开启")&&options.Any(o=>o.Text=="关闭")){
            int on=options.Single(o=>o.Text=="开启").Id,off=options.Single(o=>o.Text=="关闭").Id;
            bool? State(){
                var current=Displayed(key);
                if(key==FullFan&&Displayed(Mode)!=255)return null;
                return current==on?true:current==off?false:null;
            }
            var toggle=Btn("",()=>{
                if(State() is not bool enabled)return;
                int old=enabled?on:off,next=enabled?off:on;
                string warning=key==Pad&&enabled?"\n请先连接外接鼠标，避免失去指针控制。":"";
                _=Write($"将{label}切换为「{(enabled?"关闭":"开启")}」。"+warning,()=>machine.Bios.Change(key,old,next));
            });
            return SwitchCard(label,toggle,State,()=>State()==null?(key==FullFan&&Displayed(Mode)!=255?"仅自定义模式可用":live.Reasons.GetValueOrDefault(key,"未读取到有效状态")):key switch{
                Pad=>"控制触摸板。关闭前请连接外接鼠标。",WinKey=>"开启后禁用 Windows 键。",Lid=>"打开笔记本上盖时自动开机。",
                Boot=>"连接电源时自动开机。",FnQ=>"将自定义模式加入 Fn + Q 切换顺序。",_=>"仅在自定义模式下允许切换全速风扇。"});
        }
        int start=updates.Count;
        var line=new UniformGrid{Columns=options.Length};
        // Firmware.Change only lets dGPU mode swap with hybrid mode. Say so up front instead of failing after confirmation.
        var state=Live(()=>(key==Mode&&Displayed(key)==Extreme?"自定义 · 超能模式":options.FirstOrDefault(o=>o.Id==Displayed(key)).Text??live.Reasons.GetValueOrDefault(key,"—"))+(key==Display&&Displayed(key) is 1 or 2 or 3?"  ·  切换需经过混合模式":""));
        foreach(var option in options){
            bool picker=key==Mode&&option.Id==255;
            var activeFill=dark&&key!=Mode?Hex("35455F"):accent;
            Button button=null!;button=Btn(picker?"自定义  ▾":option.Text,()=>{
                if(picker){ShowChoices(button);return;}
                if(Displayed(key) is not int old||old==option.Id)return;
                string warning=key switch{
                    Display=>"\n可能需要重启。切换前保存工作，断开外接显示器并关闭占用独显的程序。",
                    Pad when option.Id==1=>"\n请先连接外接鼠标，避免失去指针控制。",
                    Charge=>"\n将改变电池充电策略，可能同时取消养护模式。",_=>""};
                _=Write($"将{label}切换为「{option.Text}」。"+warning,()=>{
                    if(key==Machine.WindowsPower)Native.SetPower(option.Id);else machine.Bios.Change(key,old,option.Id);
                });
            });
            if(dark&&page==0&&key!=Mode){button.Height=33;button.FontSize=14;button.Margin=new Thickness(3,2,3,2);}
            Action<bool>? paint=dark&&key==Mode?ModeTile(button,option.Id,option.Text):null;
            updates.Add(()=>{
                var current=Displayed(key);
                bool selected=current==option.Id||picker&&current==Extreme;
                button.IsEnabled=current.HasValue && !selected && (options.Any(o=>o.Id==current)||key==Mode&&current==Extreme) && (key!=FullFan ||live.Settings.GetValueOrDefault(Mode)==255) && (key!=Display||current==0||option.Id==0);
                if(picker||dark&&selected)button.IsEnabled=true;
                if(paint!=null)paint(selected);else{
                    button.Background=selected?activeFill:track;button.Foreground=selected?onAccent:dark?muted:ink;
                }
                if(!dark){
                    if(selected||button.IsEnabled)button.ClearValue(OpacityProperty);else button.Opacity=.55;
                }else if(!button.IsMouseOver)button.Opacity=selected||button.IsEnabled?1:.55;
            });
            line.Children.Add(button);
        }
        state.HorizontalAlignment=HorizontalAlignment.Right;
        updates.Add(()=>state.ToolTip=state.Text);
        if(key==Mode)modeUpdates.AddRange(updates.Skip(start));
        if(dark&&key==Mode&&page==0)return line;
        if(dark&&page==0){
            var icon=T(key switch{Display=>"\uE7F4",Charge=>"\uE83E",Pad=>"\uEFA5",_=>"\uE945"},16,Hex("A4C6FB"));
            icon.FontFamily=new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
            var box=Card(Stack(Row((26,icon),(150,T(label,15,ink,true)),(-1,state)),Gap(line,6)),10);
            box.Margin=new Thickness(5,4,5,4);return box;
        }
        if(!dark){
            state.FontSize=13;
            Grid heading;
            if(key==Mode&&page==0){
                var manage=Btn("管理方案  ›",()=>{extremeDetails=false;page=2;Render();});
                manage.Background=System.Windows.Media.Brushes.Transparent;manage.Foreground=accent;manage.Height=24;
                heading=Row((96,T(label,15,ink,true)),(-1,state),(106,manage));state.HorizontalAlignment=HorizontalAlignment.Left;
            }else heading=Row((-1,T(label,14,ink,true)),(-1,state));
            heading.Margin=new Thickness(3,0,3,0);
            return Card(Stack(heading,Gap(line,7)),12);
        }
        return Card(Stack(Row((-1,T(label,16,ink,true)),(-1,state)),Gap(line,8)),11);
    }
    UIElement PowerSetting()=>Setting("Windows 电源模式",Machine.WindowsPower,(0,"最佳能效"),(1,"均衡"),(2,"最佳性能"));
    UIElement PerformanceModes()=>Setting("性能模式",Mode,(1,"安静"),(2,"均衡"),(3,"野兽"),(255,"自定义"));
}
