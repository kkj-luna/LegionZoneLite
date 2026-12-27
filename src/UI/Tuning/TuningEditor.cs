using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    readonly Dictionary<int,int> draft=[];
    readonly Dictionary<int,Firmware.Range> ranges=[];
    bool editing,dirty;
    string? original;
    string profileName="";
    bool fanPreset;
    void SaveProfile(string name){
        if(name.Length==0 || (name.Length>14 && name!=original))throw new InvalidDataException("请填写 1–14 个字符的模式名称。");
        var profiles=ProfileStore.Load();
        if(name!=original && profiles.ContainsKey(name))throw new InvalidDataException("已有同名模式，请换一个名称。");
        Dictionary<int,int>? saved=null;
        if(original!=null&&(!profiles.TryGetValue(original,out saved)||!profiles.Remove(original)))throw new InvalidDataException("原方案已不存在，请返回模式列表。");
        profiles[name]=new(draft);
        // Negative keys are local preview offsets only. Never pass them to Firmware.Apply.
        if(fanDraft!=null)for(int i=0;i<fanDraft.Count;i++){
            int delta=fanDraft.Offset(i);if(delta!=0)profiles[name][-1000-i]=delta;
        }
        // Without a usable fan table the offsets cannot be edited, so keep the stored ones unless the preset was restored.
        else if(saved!=null&&!fanPreset)foreach(var (key,delta) in saved)if(key<0)profiles[name][key]=delta;
        ProfileStore.Save(profiles);
    }
    void LoadProfile(string name){
        if(!ProfileStore.Load().TryGetValue(name,out var edits)||edits==null)throw new InvalidDataException("未找到方案。");
        var curve=NewCurve();
        // Fan offsets are preview only. With no usable fan table, drop them instead of rejecting the CPU / GPU values.
        if(curve!=null)curve.Restore(edits);else foreach(int key in edits.Keys.Where(k=>k<0).ToArray())edits.Remove(key);
        if(edits.Count!=ranges.Count||edits.Any(k=>!ranges.TryGetValue(k.Key,out var r)||!r.Choices.Contains(k.Value)))throw new InvalidDataException("没有找到配置，或配置与当前固件不兼容。");
        fanDraft=curve;fanPreset=false;
        foreach(var pair in edits)draft[pair.Key]=pair.Value;
    }
    void Defaults(){fanPreset=true;fanDraft=NewCurve();foreach(var (id,r) in ranges)draft[id]=r.Default;}
    bool Confirm(string msg)=>MessageBox.Show(this,msg,"我的自定义模式",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    bool CanLeave()=>!changing&&(!dirty||Confirm("放弃尚未保存的修改？"));
    void Back(){editing=dirty=false;original=null;page=2;Render();}
    void OpenProfile(string? name,bool preset=false){
        try{
            if(name!=null)LoadProfile(name);else Defaults();
            var profiles=ProfileStore.Load();int n=1;while(profiles.ContainsKey($"自定义 {n}"))n++;
            profileName=name??(preset&&!profiles.ContainsKey("默认自定义")?"默认自定义":$"自定义 {n}");
            original=name;editing=true;dirty=false;Render();
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"无法打开方案");}
    }
    void RemoveProfile(string name){
        if(!Confirm($"删除本地方案「{name}」？不会改变当前硬件设置。"))return;
        try{var profiles=ProfileStore.Load();profiles.Remove(name);ProfileStore.Save(profiles);Render();}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"未能删除");}
    }
    bool extremeDetails;
    UIElement ExtremeOverview(){
        var values=machine.Bios.ExtremeDefaults;
        var status=T("",15,muted);
        void UpdateState()=>status.Text=Displayed(Mode)==Extreme?"当前正在使用超能模式":"本机固件预设  ·  非实时功耗";
        updates.Add(UpdateState);modeUpdates.Add(UpdateState);
        var pageBody=Stack(Row((150,Btn("‹  返回模式列表",()=>{extremeDetails=false;Render();})),(180,T("   超能模式",21,ink,true)),(-1,status)),
            Card(T("  官方推荐  /  只读参数     ·     右侧对照为默认自定义，不是已保存的个人方案。",14,muted),12));
        foreach(int group in new[]{1,2}){
            var rows=new StackPanel();
            rows.Children.Add(Row((-1,T("参数",14,muted)),(125,T("超能模式",14,muted)),(125,T("默认自定义",14,muted))));
            foreach(var (id,name) in Parameters.Where(pair=>pair.Key>>24==group)){
                var unit=name.Split(" (")[1].TrimEnd(')');
                bool found=ranges.TryGetValue(id,out var standard);
                var actual=values.TryGetValue(id,out int v)?$"{v} {unit}":"—";
                var row=Row((-1,T(name,15)),(125,T(actual,16,found&&v!=standard!.Default?accent:ink,true)),(125,T(found?$"{standard!.Default} {unit}":"—",15,muted)));
                rows.Children.Add(Gap(row,13));
            }
            pageBody.Children.Add(Section(group==1?"CPU":"GPU",rows));
        }
        pageBody.Children.Add(Section("风扇",FanChart(true)));
        pageBody.Children.Add(PerformanceModes());return pageBody;
    }
    UIElement Tuning(){
        if(initialized&&extremeDetails&&machine.Bios.ExtremeDefaults.Count>0)return ExtremeOverview();
        return ProfileGallery();
    }
    async Task<Dictionary<int,int>?> ReadHardware(){
        if(changing)return null;
        changing=true;IsEnabled=false;
        try{return await Task.Run(()=>{lock(machine.Gate)return machine.Bios.ReadProfile();});}
        catch(Exception e){MessageBox.Show(this,e.Message,"读取失败");return null;}
        finally{IsEnabled=true;changing=false;}
    }
    async Task ApplyDraft(string? selectedName=null){
        var edits=new Dictionary<int,int>(draft);
        var expected=await ReadHardware();if(expected==null)return;
        var diff=edits.Where(x=>expected[x.Key]!=x.Value).ToArray();
        if(diff.Length==0){MessageBox.Show(this,"硬件参数已与方案一致。");return;}
        await Write($"应用「{selectedName??profileName}」。\n仅以下 CPU / GPU 参数将写入固件（不含风扇曲线），可能导致过热或不稳定。请先保存工作。\n"+string.Join("\n",diff.Select(x=>$"{Parameters[x.Key]}：{expected[x.Key]} → {x.Value}")),()=>machine.Bios.Apply(edits,expected));
    }
    // Keep the native slider for keyboard input, snapping, dragging and accessibility.
    Grid SliderRail(Slider slider){
        var rail=new Border{Background=track,Height=5,CornerRadius=new CornerRadius(3),Margin=new Thickness(6,0,6,0)};
        var fill=new Border{Background=accent,Height=5,CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(6,0,0,0)};
        var thumb=new Border{Width=14,Height=14,Background=panel,BorderBrush=accent,BorderThickness=new Thickness(3),CornerRadius=new CornerRadius(7),HorizontalAlignment=HorizontalAlignment.Left};
        var host=new Grid{Height=26};slider.Opacity=0;slider.Cursor=System.Windows.Input.Cursors.Hand;
        host.Children.Add(rail);host.Children.Add(fill);host.Children.Add(thumb);host.Children.Add(slider);
        void Draw(){
            double x=Math.Max(0,host.ActualWidth-14)*slider.Value/Math.Max(1,slider.Maximum);
            fill.Width=x;thumb.Margin=new Thickness(x,0,0,0);
            thumb.Background=slider.IsKeyboardFocused?accent:panel;
        }
        host.SizeChanged+=(_,_)=>Draw();slider.ValueChanged+=(_,_)=>Draw();slider.IsKeyboardFocusedChanged+=(_,_)=>Draw();return host;
    }
    UIElement Parameter(int id){
        var range=ranges[id];var values=range.Choices;
        var parts=Parameters[id].Split(" (");string unit=parts[1].TrimEnd(')');
        var value=T($"{draft[id]} {unit}",16,accent,true);value.HorizontalAlignment=HorizontalAlignment.Right;
        var slider=new Slider{Tag=id,Minimum=0,Maximum=values.Length-1,Value=Array.IndexOf(values,draft[id]),IsSnapToTickEnabled=true,TickFrequency=1,SmallChange=1,LargeChange=1,IsMoveToPointEnabled=true,IsEnabled=values.Length>1};
        slider.ValueChanged+=(_,_)=>{int v=values[(int)Math.Round(slider.Value)];draft[id]=v;dirty=true;value.Text=$"{v} {unit}";};
        var caption=T(parts[0],15,ink,true);caption.ToolTip=Parameters[id]+"  ·  固件提供 "+values.Length+" 个档位";
        var max=T($"{values[^1]} {unit}",12,muted);max.HorizontalAlignment=HorizontalAlignment.Right;
                var steps=values.Zip(values.Skip(1),(a,b)=>b-a).Distinct().ToArray();
        string hint=steps.Length==1?$"步长 {steps[0]} {unit}":$"{values.Length} 档";
        var def=T($"预设 {range.Default} {unit}  ·  {hint}",12,muted);
        slider.ToolTip=def.ToolTip=steps.Length==1?hint:string.Join(" / ",values)+" "+unit;def.HorizontalAlignment=HorizontalAlignment.Center;
        var block=Stack(Row((-1,caption),(74,value)),Gap(SliderRail(slider),8),Row((52,T($"{values[0]} {unit}",12,muted)),(-1,def),(52,max)));
        block.Margin=new Thickness(16,12,16,16);return block;
    }
    UIElement Section(string name,UIElement content){
        var header=T(name,20,ink,true);header.VerticalAlignment=VerticalAlignment.Top;header.Margin=new Thickness(4,9,0,0);
        return Card(Row((110,header),(-1,content)),18);
    }
    UIElement Group(int type){
        var grid=new UniformGrid{Columns=2};
        foreach(int id in Parameters.Keys.Where(id=>id>>24==type&&ranges.ContainsKey(id)))grid.Children.Add(Parameter(id));
        return grid;
    }
    UIElement Editor(){
        var root=new DockPanel{Background=bg};
        void Pin(UIElement child,Dock side){var frame=new Border{Background=panel,Padding=new Thickness(24,10,24,10),Child=child};DockPanel.SetDock(frame,side);root.Children.Add(frame);}
        Pin(Row((184,Btn("‹   我的自定义模式",()=>{if(CanLeave())Back();})),(-1,T(original==null?"    新建自定义模式":"    编辑自定义模式",20,ink,true)),(150,Btn("读取当前参数",async ()=>{
            if(!Confirm("用当前固件参数替换编辑中的数值？本地方案不会更改。"))return;
            if(await ReadHardware() is {} result){foreach(var pair in result)draft[pair.Key]=pair.Value;dirty=true;Render();}
        }))),Dock.Top);
        var apply=Btn("应用到设备",()=>_=ApplyDraft());
        void UpdateApply(){apply.IsEnabled=Displayed(Mode)==255&&Native.Ac()&&Admin&&Target;apply.Opacity=apply.IsEnabled?1:.45;}
        updates.Add(UpdateApply);modeUpdates.Add(UpdateApply);
        var save=Btn("保存",()=>{
            try{SaveProfile(profileName.Trim());Back();}catch(Exception ex){MessageBox.Show(this,ex.Message,"保存失败");}
        },true);
        Pin(Row((198,Btn("恢复预设模式参数",()=>{if(Confirm("将 CPU、GPU 和风扇预览恢复为固件预设？")){Defaults();dirty=true;Render();}})),(-1,Live(()=>apply.IsEnabled?"   保存仅写入本地，应用前会确认差异。":"   应用需管理员权限、接电并切到自定义模式。",true)),(145,apply),(122,save)),Dock.Bottom);
        var box=new TextBox{Text=profileName,CaretBrush=ink,MaxLength=Math.Max(14,original?.Length??0),Foreground=ink,Background=track,BorderBrush=edge,Padding=new Thickness(12,8,12,8),FontSize=17,VerticalContentAlignment=VerticalAlignment.Center};
        var count=T("",14,muted);void Count()=>count.Text=$"   {box.Text.Length} / {box.MaxLength}";Count();
        box.TextChanged+=(_,_)=>{profileName=box.Text;dirty=true;Count();};
        var body=Stack(Section("模式名称",Row((-2,box),(90,count),(-1,T("CPU / GPU  ·  本地方案",14,muted)))),Section("CPU",Group(1)),Section("GPU",Stack(T("    GPU 超频与核心 / 显存偏移尚未验证，暂不开放。",14,muted),Group(2))),
            Section("电源模式",Stack(T("   以下设备开关单独确认生效，不随方案保存。",14,muted),PowerSetting())),
            Section("风扇",Stack(Setting("风扇全速（自定义模式）",FullFan,(0,"关闭"),(1,"开启")),FanChart())));
        body.Margin=new Thickness(22,12,22,24);root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});return root;
    }

    UIElement FanChart(bool extreme=false){
        if(!extreme&&fanDraft!=null)return InteractiveFans(fanDraft);
        var tables=extreme?machine.ExtremeFans:machine.FanTables;
        var charts=Stack(T(extreme?"  超能模式温度 / 转速曲线  ·  固件原表，只读":"  无法确认双风扇联动范围，仅显示固件原表",15,muted));
        if(tables.Count==0){charts.Children.Add(Gap(T("  未读取到有效的温度与转速节点。",14,muted)));return charts;}
        foreach(var table in tables){
            var points=table.Points;var rpm=points.Select(p=>p.Rpm).ToArray();
            var range=extreme?$"{points.Length} 个节点  ·  RPM":table.Valid?$"{table.Min}–{table.Max} RPM  ·  步长 {table.Step} RPM":"调速范围未确认，仅显示原表";
            charts.Children.Add(Gap(T($"  {table.Name}    /    {range}",15,ink,true),20));
            double max=Math.Max(1000,Math.Ceiling(points.Max(p=>p.Rpm)/1000d)*1000);
            if(table.Valid)max=table.Max;
            double end=Math.Max(100,points.Max(p=>p.Temp));
            var canvas=new Canvas{Height=220,Margin=new Thickness(8,8,20,8)};
            void DrawCurve(){
                canvas.Children.Clear();double width=Math.Max(1,canvas.ActualWidth-60);
                void Place(UIElement item,double x,double y){Canvas.SetLeft(item,x);Canvas.SetTop(item,y);canvas.Children.Add(item);}
                for(int i=0;i<=4;i++){
                    double y=12+44*i;
                    Place(new Border{Height=1,Width=width,Background=edge},50,y);
                    Place(T($"{max*(4-i)/4:0}",12,muted),0,y-8);
                    Place(T($"{end*i/4:0}°C",12,muted),40+width*i/4,194);
                }
                var line=new System.Windows.Shapes.Polyline{Stroke=accent,StrokeThickness=2};
                for(int i=0;i<points.Length;i++)line.Points.Add(new Point(50+width*points[i].Temp/end,188-176*rpm[i]/max));
                var area=new System.Windows.Shapes.Polygon{Fill=accent,Opacity=.12,Points=new PointCollection(line.Points)};
                area.Points.Add(new Point(line.Points[^1].X,188));area.Points.Add(new Point(line.Points[0].X,188));
                canvas.Children.Add(area);canvas.Children.Add(line);
                for(int i=0;i<points.Length;i++){
                    var p=line.Points[i];Place(new Border{Width=10,Height=10,Background=accent,BorderBrush=panel,BorderThickness=new Thickness(1),RenderTransform=new RotateTransform(45,5,5),ToolTip=$"{points[i].Temp} °C  ·  {rpm[i]} RPM"},p.X-5,p.Y-5);
                }
            };
            canvas.SizeChanged+=(_,_)=>DrawCurve();charts.Children.Add(canvas);
        }
        return charts;
    }
}
