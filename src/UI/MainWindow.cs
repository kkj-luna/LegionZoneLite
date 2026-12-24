using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using static System.Windows.HorizontalAlignment;

namespace LegionZoneLite;
internal sealed partial class MainWindow : Window
{
    static IEnumerable<DependencyObject> Descendants(DependencyObject node){
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){
            var child=VisualTreeHelper.GetChild(node,i);yield return child;
            foreach(var item in Descendants(child))yield return item;
        }
    }
    [STAThread] static void Main(string[] args){
        var app=new Application();
        if(args is ["--check-gallery"]){
            FileName=Path.Combine(Path.GetTempPath(),Path.GetRandomFileName(),"theme.txt");
            var test=new MainWindow{initialized=true};
            foreach(int id in Firmware.Parameters.Keys){
                test.ranges[id]=new Firmware.Range(10,[10,20]);test.machine.Bios.ExtremeDefaults[id]=20;
            }
            test.Defaults();test.SaveProfile("本地静音");test.draft[Firmware.Parameters.Keys.First()]=20;test.SaveProfile("超能模式");
            if(!test.Choices().Select(c=>c.Type).SequenceEqual(new[]{Kind.Default,Kind.Boost,Kind.Local,Kind.Local}))throw new InvalidOperationException("方案类型");
            foreach(bool style in new[]{true,false})foreach(int tab in new[]{0,1,2,3}){
                test.dark=style;test.page=tab;test.Render();var root=(FrameworkElement)test.Content;
                root.Measure(new Size(920,640));root.Arrange(new Rect(0,0,920,640));root.UpdateLayout();
                var buttons=Descendants(root).OfType<Button>().ToArray();
                if(style&&tab==1){
                    var pad=buttons.Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="触摸板");
                    foreach(var (raw,expected) in new (int?,string)[]{(0,"已开启"),(1,"已关闭"),(null,"不可用")}){
                        test.live.Settings[Firmware.Pad]=raw;
                        foreach(var update in test.updates)update();
                        if(pad.IsEnabled!=raw.HasValue||System.Windows.Automation.AutomationProperties.GetItemStatus(pad)!=expected)throw new InvalidOperationException("触摸板状态映射");
                    }
                }
                if(tab==2&&buttons.Count(b=>b.Content as string=="应用")!=4)throw new InvalidOperationException("应用卡片");
                if(tab==0&&!buttons.Any(b=>b.Tag is 255||b.Content as string=="自定义  ▾"))throw new InvalidOperationException("选择入口");
                if(tab==0){
                    if(buttons.Any(b=>b.Tag is Firmware.Extreme||b.Content as string=="超能"))throw new InvalidOperationException("超能不应占用独立入口");
                    test.previewMode=Firmware.Extreme;test.RepaintMode();
                    var custom=buttons.Single(b=>b.Tag is 255||b.Content as string=="自定义  ▾");
                    if(!custom.IsEnabled||(style?custom.Foreground!=ModeColor(255):custom.Background!=test.accent))throw new InvalidOperationException("超能未归入自定义");
                    test.previewMode=null;test.RepaintMode();
                }
                if(tab==3&&!Descendants(root).OfType<TextBlock>().Any(t=>t.Text=="LgionZone拯救者风格"))throw new InvalidOperationException("主题说明");
            }
            test.LoadProfile("超能模式");if(test.draft[Firmware.Parameters.Keys.First()]!=20)throw new InvalidOperationException("同名方案");
            File.Delete(ProfileFile);test.machine.Dispose();Console.WriteLine("双主题、首页入口、方案列表、同名方案与应用卡片检查通过（模拟数据）");return;
        }
        if(args is ["--check"]){
            FileName=Path.Combine(Path.GetTempPath(),Path.GetRandomFileName(),"theme.txt");
            var test=new MainWindow();
            if(Firmware.Target)test.Subscribe();
            test.Select(true);
            if(!new MainWindow().dark)throw new InvalidOperationException("Cockpit restore");
            test.Select(false);
            if(new MainWindow().dark)throw new InvalidOperationException("Fluent restore");
            Task.Run(test.reader.Read).GetAwaiter().GetResult();Thread.Sleep(150);
            Task.Run(test.reader.Read).GetAwaiter().GetResult();Thread.Sleep(150);
            if(test.reader.Values[0]==null || test.reader.Values[2]==null)throw new InvalidOperationException("Metrics");
            Task.Run(()=>test.machine.Read(test.reader)).GetAwaiter().GetResult();
            Console.WriteLine($"CPU {test.reader.Values[0]} GPU {test.reader.Values[1]} RAM {test.reader.Values[2]} {test.machine.View.Gpu} {test.machine.View.Cpu} 电源模式 {Native.PowerMode()} {test.machine.View.Power} {test.machine.View.Status} 参数 {test.machine.Bios.Limits.Count}");
            if(Firmware.Target && test.machine.Bios.Limits.Count!=13)Environment.ExitCode=1;
            test.initialized=true;
            foreach(var (id,r) in test.machine.Bios.Limits){test.ranges[id]=r;test.draft[id]=r.Default;}
            if(test.ranges.Count>0){
                test.SaveProfile("test");test.draft.Clear();test.LoadProfile("test");
                if(test.draft.Count!=test.ranges.Count)throw new InvalidOperationException("配置恢复");
                test.live=test.machine.View;
                foreach(var table in test.machine.FanTables){
                    Console.WriteLine($"{table.Name} {table.Min}–{table.Max} RPM / {table.Step}，试调可用 {table.Valid}");
                    if(!table.Valid)continue;
                    var rpm=table.Points.Select(p=>p.Rpm).ToArray();
                    for(int i=0;i<rpm.Length;i++){
                        var (lo,hi)=table.Bounds(i,rpm);
                        if(lo>rpm[i]||hi<rpm[i]||lo<table.Min||hi>table.Max||i+1>=table.UpStart&&i+1<=table.UpEnd&&lo<rpm[i])throw new InvalidOperationException("风扇节点边界");
                    }
                }
                if(test.machine.Bios.HasExtreme){
                    if(EventMode(Firmware.Extreme)!=224||!Firmware.Valid(Firmware.Mode,224))throw new InvalidOperationException("超能状态识别");
                    Console.WriteLine($"超能：{test.machine.Bios.ExtremeDefaults.Count} 项，风扇表 {test.machine.ExtremeFans.Count} 组");
                    foreach(bool style in new[]{true,false}){
                        test.dark=style;test.page=2;test.extremeDetails=true;test.Render();
                        var view=(FrameworkElement)test.Content;view.Measure(new Size(920,640));view.Arrange(new Rect(0,0,920,640));view.UpdateLayout();
                        if(Descendants(view).OfType<Slider>().Any())throw new InvalidOperationException("超能预设应只读");
                    }
                    test.extremeDetails=false;
                }
                test.OpenProfile(null);
                if(!test.editing||test.original!=null||test.dirty)throw new InvalidOperationException("新建方案");
                try{test.SaveProfile("test");throw new InvalidOperationException("重名覆盖");}catch(InvalidDataException){}
                test.Back();test.OpenProfile("test");
                foreach(bool style in new[]{true,false}){
                    test.dark=style;test.Render();var editor=(FrameworkElement)test.Content;
                    editor.Measure(new Size(920,640));editor.Arrange(new Rect(0,0,920,640));editor.UpdateLayout();
                    if(test.fanDraft is {} curve){
                        int handles=Descendants(editor).OfType<Border>().Count(b=>b.Tag as string=="fan-node");
                        if(handles!=curve.Count)throw new InvalidOperationException("拖动节点数");
                        for(int i=0;i<curve.Count;i++){
                            var (lo,hi)=curve.Limits(i);curve.Set(i,100000);
                            if(curve.Offset(i)!=hi)throw new InvalidOperationException("节点上限");
                            curve.Set(i,-100000);if(curve.Offset(i)!=lo)throw new InvalidOperationException("节点下限");
                            curve.Reset();
                        }
                        curve.Set(0,1);
                        Console.WriteLine($"{handles} 个可拖动节点，双风扇上下限通过");
                    }
                    var sliders=Descendants(editor).OfType<Slider>().Where(s=>s.Tag is int).ToArray();
                    if(sliders.Length!=test.ranges.Count)throw new InvalidOperationException("滑块数量");
                    foreach(var slider in sliders){
                        int id=(int)slider.Tag;var options=test.ranges[id].Choices;
                        for(int i=0;i<options.Length;i++){
                            slider.Value=i;if(test.draft[id]!=options[i])throw new InvalidOperationException("档位映射");
                        }
                    }
                }
                var savedOffset=test.fanDraft?.Offset(0);
                test.SaveProfile("重命名");test.Back();test.Defaults();test.LoadProfile("重命名");
                if(test.fanDraft?.Offset(0)!=savedOffset||test.draft.Keys.Any(k=>k<0))throw new InvalidOperationException("风扇预览存取隔离");
                if(test.Profiles().ContainsKey("test")||test.draft.Any(p=>p.Value!=test.ranges[p.Key].Choices[^1]))throw new InvalidOperationException("重命名回读");
                test.Defaults();Console.WriteLine("新建、重名保护、编辑、双主题滑块全档位和重命名回读通过");
                File.Delete(ProfileFile);
            }
            test.live=test.machine.View;
            foreach(bool style in new[]{true,false})foreach(int n in new[]{0,1,2,3}){test.page=n;test.dark=style;test.Render();var root=(FrameworkElement)test.Content;root.Measure(new Size(1140,760));root.Arrange(new Rect(0,0,1140,760));root.UpdateLayout();}
            if(test.ranges.Count>0){
                if(test.ranges[0x0202FF00].Choices.Contains(61)||!test.ranges[0x0202FF00].Choices.Contains(60))throw new InvalidOperationException("离散值检测");
                test.draft[0x0202FF00]=61;test.SaveProfile("invalid");
                try{test.LoadProfile("invalid");throw new InvalidOperationException("无效配置被接受");}catch(InvalidDataException){}
                File.Delete(ProfileFile);
            }
            Console.WriteLine($"硬件详情 {test.live.Hardware.Length} 字符，风扇表 {test.live.Hardware.Contains("风扇 1")}，双主题布局已检查");
            using(var counter=new CpuFrequency()){
                if(CpuFrequency.Valid(0)||counter.Read(0).StartsWith("0 MHz"))throw new InvalidOperationException("频率回退");
                Thread.Sleep(550);Console.WriteLine(counter.Read(0));
                if(counter.Read(4200)!="4200 MHz")throw new InvalidOperationException("频率优先级");
            }
            Console.WriteLine(Panel.Inspect()?.ToString()??"未识别可切换内屏");
            test.page=0;test.Render();
            if(test.modeUpdates.Count==0)throw new InvalidOperationException("模式刷新绑定");
            test.changing=true;
            long now=System.Diagnostics.Stopwatch.GetTimestamp();
            test.ModeSignal("SMART_FAN_MODE",now,2);
            test.ModeSignal("THERMAL_MODE",now-1,3);
            if(test.Displayed(Firmware.Mode)!=2||EventMode(0)!=null||EventMode(255)!=255)throw new InvalidOperationException("旧模式事件覆盖");
            test.ModeSignal("THERMAL_MODE",now+1,3);
            if(test.Displayed(Firmware.Mode)!=3||test.live.Settings.GetValueOrDefault(Firmware.Mode)!=test.machine.View.Settings.GetValueOrDefault(Firmware.Mode))throw new InvalidOperationException("事件状态隔离");
            Console.WriteLine("模式快速路径、未知值与乱序事件检查通过");
            test.CheckSlowMode();
            test.stopped=true;
            Console.WriteLine(string.Join(", ",test.subscriptions.Select(x=>x.Key+":"+x.Value)));
            var history=new MonitorData();
            history.Times.Add(Environment.TickCount64-61000);
            foreach(var series in history.History)series.Add(100);
            history.Read();
            if(history.Times.Count!=1||history.History.Any(x=>x.Count!=1))throw new InvalidOperationException("历史时间轴");
            test.machine.Dispose();
            File.Delete(FileName);
            return;
        }
        var win=new MainWindow();
        if(args is ["--preview",var folder]){win.Preview(folder);return;}
        if(args is ["--preview-modes",var target]){win.PreviewModes(target);return;}
        app.Run(win);
    }
    static string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LegionZoneLite","theme.txt");
    static readonly string[] Tabs=["首页","我的设备","高级调校","主题设置"];
    static readonly string[] Names=["CPU","GPU","内存"];
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(500)};
    readonly MonitorData reader=new();
    MonitorData info=new();
    readonly List<Action> updates=[];
    bool dark,busy;
    int page;
    Brush bg=null!,panel=null!,edge=null!,ink=null!,muted=null!,accent=null!,track=null!;
    static Brush Hex(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+s));
    MainWindow(){
        Title="Legion Zone Lite · R2";Width=1280;Height=840;MinWidth=920;MinHeight=640;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI");UseLayoutRounding=true;
        try{dark=File.ReadAllText(FileName).Trim()=="Cockpit";}catch(IOException){}catch(UnauthorizedAccessException){}
        Render();
        Loaded+=async (_,_)=>{InitializePanel();StartSync();timer.Start();await Sample();};
        timer.Tick+=async (_,_)=>{if(WindowState==WindowState.Minimized){CheckSupply();return;}await Sample();};
        StateChanged+=async (_,_)=>{if(initialized && WindowState!=WindowState.Minimized){RequestKeys(allKeys);await Sample();}};
        Closing+=(_,e)=>{if(editing&&!CanLeave())e.Cancel=true;};
        Closed+=(_,_)=>{stopped=true;fallback.Stop();timer.Stop();verifyMode.Stop();_ = Task.Run(machine.Dispose);};
    }
    async Task Sample(){
        if(busy||changing||WindowState==WindowState.Minimized)return;
        busy=true;
        try{
            await Task.Run(()=>{reader.Read();machine.Read(reader);});
            live=machine.View;
            if(!initialized){
                initialized=true;
                foreach(var (id,r) in machine.Bios.Limits){ranges[id]=r;draft[id]=r.Default;}
                if(page is 0 or 1 or 2)Render();
            }
            info=new MonitorData{Memory=reader.Memory,Storage=reader.Storage,Times=[..reader.Times],Disk=reader.Disk,Values=[..reader.Values],History=reader.History.Select(h=>h.ToList()).ToArray()};
            foreach(var update in updates)update();
        }catch(Exception ex){Title="Legion Zone Lite  ·  采样失败："+ex.GetType().Name;}
        finally{busy=false;}
    }
    TextBlock T(string s,double size=16,Brush? color=null,bool bold=false)=>new(){Text=s,FontSize=size,Foreground=color??ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    static StackPanel Stack(params UIElement[] items){var p=new StackPanel();foreach(var i in items)p.Children.Add(i);return p;}
    static Grid Row(params (double width,UIElement element)[] items){
        var g=new Grid();foreach(var (w,e) in items){g.ColumnDefinitions.Add(new(){Width=w>0?new GridLength(w):new GridLength(-w,GridUnitType.Star)});Grid.SetColumn(e,g.Children.Count);g.Children.Add(e);}return g;
    }
    Border Card(UIElement child,int pad=20)=>new(){Background=panel,BorderBrush=edge,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(dark?12:14),Margin=new Thickness(7),Padding=new Thickness(pad),Child=child};
    static TItem Gap<TItem>(TItem item,int y=12) where TItem:FrameworkElement{item.Margin=new Thickness(0,y,0,0);return item;}
    Button Btn(string text,Action action,bool active=false){
        var b=new Button{Content=text,Height=43,Margin=new Thickness(4),FontSize=15,Cursor=System.Windows.Input.Cursors.Hand,Foreground=active?Brushes.White:ink,Background=active?accent:track,BorderThickness=new Thickness(0)};
        var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(BackgroundProperty));
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(HorizontalAlignmentProperty,Center);presenter.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);frame.AppendChild(presenter);
        b.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};
        b.MouseEnter+=(_,_)=>b.Opacity=.76;b.MouseLeave+=(_,_)=>b.Opacity=1;b.Click+=(_,_)=>action();return b;
    }
    void Render(){
        updates.Clear();modeUpdates.Clear();
        bg=Hex(dark?"101115":"F3F6FB");panel=Hex(dark?"1C1E24":"FFFFFF");edge=Hex(dark?"303239":"DFE5EE");ink=Hex(dark?"F5F6FA":"192438");muted=Hex(dark?"A6A9B4":"607089");accent=Hex(dark?"3469ED":"2664DB");track=Hex(dark?"282B32":"E9EFF8");Background=bg;
        if(editing){Content=Editor();foreach(var update in updates)update();return;}
        var dock=new DockPanel{Background=dark&&page==1?new LinearGradientBrush(Color.FromRgb(22,26,33),Color.FromRgb(17,19,23),90):dark?new LinearGradientBrush(Color.FromRgb(4,5,7),Color.FromRgb(10,12,16),90):bg};
        var nav=new StackPanel();
        var brand=T(dark?"LZ":"//  Legion Zone Lite",dark?23:19,ink,true);brand.HorizontalAlignment=Center;brand.Margin=new Thickness(0,15,0,32);if(dark){
            nav.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(Emblem),Fill=new LinearGradientBrush(Colors.White,Color.FromRgb(132,158,207),90),Stretch=System.Windows.Media.Stretch.Fill,Width=36,Height=34,Margin=new Thickness(0,18,0,31)});
        }else nav.Children.Add(brand);
        string[] glyphs=["\uE80F","\uE7F8","\uE9E9","\uE713"];
        for(int i=0;i<Tabs.Length;i++){
            int n=i;var button=Btn(Tabs[n],()=>{extremeDetails=false;page=n;Render();},page==i);
            button.Width=dark?56:165;
            if(dark){
                var icon=T(glyphs[i],21,page==i?Brushes.White:muted);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.HorizontalAlignment=Center;
                button.Content=icon;icon.FontSize=24;System.Windows.Automation.AutomationProperties.SetName(button,Tabs[i]);
                button.ToolTip=Tabs[i];button.Height=56;button.Margin=new Thickness(6,6,6,12);
                button.Background=page==i?new LinearGradientBrush(Color.FromRgb(34,40,49),Color.FromRgb(35,57,99),90):Brushes.Transparent;
            }
            nav.Children.Add(button);
        }
        var bar=new Border{Child=nav,Background=dark?Hex("13161B"):Hex("E8EEF7"),BorderBrush=edge,BorderThickness=new Thickness(0,0,1,0),Padding=new Thickness(dark?5:12)};DockPanel.SetDock(bar,Dock.Left);dock.Children.Add(bar);
        var body=new StackPanel{Margin=new Thickness(20,22,20,24)};
        var title=T(page==0?info.Model:dark&&page==1?"硬件详情":page==2?"我的自定义模式":Tabs[page],26,ink,true);title.Margin=new Thickness(8,0,0,12);
        if(!dark||page!=0)body.Children.Add(Row((-1,title),(156,Btn(dark?"主题 · 暗黑电竞":"主题 · 现代简约",()=>{extremeDetails=false;page=3;Render();}))));
        body.Children.Add(page switch{0=>Dashboard(),1=>Devices(),2=>Tuning(),_=>Themes()});
        dock.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});Content=dock;
        foreach(var update in updates)update();
    }
    string Percent(int n)=>info.Values[n] is double v?$"{v:F0}%":"—";
    string Detail(int n)=>n switch{0=>info.Processor,1=>live.Gpu.Contains("显存")?"NVIDIA 独立显卡":"最忙的 GPU 引擎",_=>info.Memory};
    UIElement Graph(int n){
        var color=new[]{accent,Hex("009682"),Hex("8058CD")}[n];
        var plot=new Plot(color,track){Height=72};var detail=T("",14,muted);var value=T("",36,ink,true);
        updates.Add(()=>{plot.Times=[..info.Times];plot.Points=[..info.History[n]];plot.InvalidateVisual();detail.Text=Detail(n);value.Text=Percent(n);});

        return Card(Stack(T("●   "+Names[n],19,color,true),Gap(detail),Gap(value),Gap(plot,18),Gap(T("最近 60 秒",13,muted))));
    }
    StackPanel Meter(bool memory){
        var number=T("",18,ink,true);number.HorizontalAlignment=Right;var detail=T("",14,muted);
        var fill=new Border{Background=accent,CornerRadius=new CornerRadius(4),HorizontalAlignment=HorizontalAlignment.Left};
        var rail=new Border{Height=9,Background=track,CornerRadius=new CornerRadius(4),Child=fill};
        void Update(){double v=memory?info.Values[2]??0:info.Disk;number.Text=memory?Percent(2):info.Storage=="—"?"—":$"{v:F0}%";detail.Text=memory?info.Memory:info.Storage;fill.Width=rail.ActualWidth*v/100;}
        rail.SizeChanged+=(_,_)=>Update();updates.Add(Update);
        return Stack(Row((-1,T(memory?"内存":"存储空间",16,ink,true)),(72,number)),Gap(rail),Gap(detail));
    }
    UIElement Dashboard(){
        var p=new StackPanel();
        if(dark)return Cockpit();
        p.Children.Add(Row((-1,Graph(0)),(-1,Graph(1)),(-1,Graph(2))));p.Children.Add(Card(Meter(false),15));
        p.Children.Add(Controls());return p;
    }
    UIElement Themes(){
        UIElement Choice(bool cockpit){bool selected=cockpit==dark;var card=Card(Stack(T(cockpit?"暗黑电竞":"现代简约",21,ink,true),Gap(T(cockpit?"LgionZone拯救者风格":"侧边导航 · 趋势卡片",15,muted)),Gap(Btn(selected?"当前主题":"应用主题",()=>Select(cockpit),selected),24)),24);if(selected)card.BorderBrush=accent;return card;}
        return Stack(T("  切换后立即生效，下次启动会保留选择。",15,muted),Gap(Row((-1,Choice(true)),(-1,Choice(false))),20));
    }
    void Select(bool cockpit){
        dark=cockpit;Render();
        try{Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);File.WriteAllText(FileName,dark?"Cockpit":"Fluent");}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){MessageBox.Show("主题已切换，但无法保存到本地。",Title);}
    }
    void Preview(string folder){
        Directory.CreateDirectory(folder);
        previewDetails=new("DEMO-0001","NVIDIA GeForce RTX 5060 Laptop GPU","3840 × 2160 · 160 Hz","Micron Technology 16 GB / 条 · 5600 MT/s","NVMe SSD (512 GB)","LENOVO  ·  示例主板","Intel Wi-Fi 6E","Realtek High Definition Audio","锂离子电池\n设计容量 80 Wh");
        live=live with{Settings=new(){[Firmware.Pad]=0,[Firmware.WinKey]=0,[Firmware.Lid]=1,[Firmware.Boot]=0},Status="界面预览 · 模拟数据"};
        foreach(bool style in new[]{true,false})foreach(int tab in new[]{0,1,2,3}){
            dark=style;page=tab;Render();var root=(FrameworkElement)Content;root.Measure(new Size(1200,800));root.Arrange(new Rect(0,0,1200,800));root.UpdateLayout();
            var bitmap=new RenderTargetBitmap(1200,800,96,96,PixelFormats.Pbgra32);bitmap.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var file=File.Create(Path.Combine(folder,$"{style}-{page}.png"));encoder.Save(file);
        }
    }
}
