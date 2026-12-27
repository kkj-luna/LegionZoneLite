using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    // Same shape the Lenovo provider returns without elevation: a set that enumerates a null row.
    internal sealed class NullRows(object?[]? items){public object?[]? ExecQuery(string query)=>items;}
    internal static void CheckGallery(){
        AppSettings.UseTemporaryDirectory();
        var test=new MainWindow{initialized=true};
        foreach(bool enabled in new[]{true,false}){
            AppSettings.SaveTheme(enabled);
            AppSettings.SaveAutoPanel(!enabled);
            if(AppSettings.LoadTheme()!=enabled||AppSettings.LoadAutoPanel()==enabled)throw new InvalidOperationException("本地偏好回读");
        }
        foreach(int id in Firmware.Parameters.Keys){
            test.ranges[id]=new Firmware.Range(10,[10,20]);test.machine.Bios.ExtremeDefaults[id]=20;
        }
        test.Defaults();test.SaveProfile("本地静音");test.draft[Firmware.Parameters.Keys.First()]=20;test.SaveProfile("超能模式");
        if(!test.Choices().Select(c=>c.Type).SequenceEqual(new[]{Kind.Default,Kind.Boost,Kind.Local,Kind.Local}))throw new InvalidOperationException("方案类型");
        test.Select(false);test.SetFluentDark(true);test.Select(true);test.Select(false);
        if(!AppSettings.LoadFluentDark()||AppSettings.LoadTheme())throw new InvalidOperationException("简约深色未保留");
        test.SetFluentDark(false);
        if(AppSettings.LoadFluentDark())throw new InvalidOperationException("简约浅色未保留");
        foreach(var (style,night) in new[]{(true,false),(false,false),(false,true)})foreach(int tab in new[]{0,1,2,3}){
            test.fluentDark=night;
            test.dark=style;test.page=tab;test.Render();var root=(FrameworkElement)test.Content;
            root.Measure(new Size(920,640));root.Arrange(new Rect(0,0,920,640));root.UpdateLayout();
            var buttons=Descendants(root).OfType<Button>().ToArray();
            if((style&&tab==1)||(!style&&tab==0)){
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
                // dGPU mode swaps with hybrid only (see Firmware.Change); the other targets must not be clickable.
                foreach(var (raw,text,on) in new (int,string,bool)[]{(3,"集显",false),(3,"智能",false),(3,"混合",true),(1,"独显",false),(2,"独显",false),(1,"混合",true),(0,"独显",true),(0,"集显",true)}){
                    test.live.Settings[Firmware.Display]=raw;foreach(var update in test.updates)update();
                    if(buttons.Single(b=>b.Content as string==text).IsEnabled!=on)throw new InvalidOperationException("显卡模式可达性 "+raw+" "+text);
                }
                test.live.Settings.Remove(Firmware.Display);foreach(var update in test.updates)update();
            }
            if(tab==3&&!Descendants(root).OfType<TextBlock>().Any(t=>t.Text=="LgionZone拯救者风格"))throw new InvalidOperationException("主题说明");
        }
        test.LoadProfile("超能模式");if(test.draft[Firmware.Parameters.Keys.First()]!=20)throw new InvalidOperationException("同名方案");
        // No fan table exists in this process: stored fan offsets must neither block loading nor be lost on save.
        var store=ProfileStore.Load();store["无风扇表"]=new(test.draft){[-1000]=300};ProfileStore.Save(store);
        test.LoadProfile("无风扇表");test.original="无风扇表";test.SaveProfile("无风扇表");
        if(test.draft.Count!=test.ranges.Count||!ProfileStore.Load()["无风扇表"].TryGetValue(-1000,out int kept)||kept!=300)throw new InvalidOperationException("无风扇表时的方案加载与保存");
        // Restoring the preset is an explicit request to discard those offsets.
        test.Defaults();test.SaveProfile("无风扇表");
        if(ProfileStore.Load()["无风扇表"].ContainsKey(-1000))throw new InvalidOperationException("恢复预设应清除风扇偏移");
        File.Delete(AppSettings.AppearanceFile);
        File.Delete(AppSettings.ThemeFile);
        File.Delete(AppSettings.PanelPreference);
        File.Delete(AppSettings.ProfileFile);
        test.machine.Dispose();
        if(Firmware.Rows(new NullRows([null,"a",null,"b"]),"LENOVO_NONE").Count!=2||Firmware.Rows(new NullRows(null),"LENOVO_NONE").Count!=0||Firmware.Rows(new NullRows([]),"LENOVO_NONE").Count!=0)throw new InvalidOperationException("WMI 空行过滤");
        if(Panel.Pick([48,50,60,75,100,119,120,144,160])!=(60,160)||Panel.Pick([59,60,165])!=(60,165)||Panel.Pick([60,50])!=null||Panel.Pick([60])!=null)throw new InvalidOperationException("内屏档位识别");
        test.Fault("采样失败：测试");test.Recover("模式回读失败");if(test.Title!=MainWindow.BaseTitle+"  ·  采样失败：测试")throw new InvalidOperationException("标题栏提示");
        test.Recover("采样失败");if(test.Title!=MainWindow.BaseTitle)throw new InvalidOperationException("标题栏提示清除");
        // Long-term vs short-term power is judged on the merged values, not only on the keys being edited.
        var limits=new Dictionary<int,int>{[0x0102FF00]=80,[0x0101FF00]=90};
        if(!Firmware.Exceeds(new(){{0x0102FF00,100}},limits)||Firmware.Exceeds(new(){{0x0102FF00,85}},limits)||Firmware.Exceeds(new(){{0x0102FF00,95},{0x0101FF00,100}},limits)||Firmware.Exceeds(new(){{0x0102FF00,100}},new(){{0x0102FF00,80}}))throw new InvalidOperationException("长期功耗校验");
        // Repeated identical failures are recorded once; a different one is appended.
        Faults.Add("测试",new InvalidOperationException("first"));Faults.Add("测试",new InvalidOperationException("first"));Faults.Add("测试",new InvalidOperationException("second"));
        if(Faults.Report().Split("first").Length!=2||Faults.Report().Split("second").Length!=2)throw new InvalidOperationException("后台错误记录");
        ErrorLog.Write(new InvalidOperationException("log check"),true);ErrorLog.Write(null,false);
        string errorLog=File.Exists(ErrorLog.Path)?File.ReadAllText(ErrorLog.Path):"";
        if(!errorLog.Contains("log check")||!errorLog.Contains("未知异常"))throw new InvalidOperationException("错误日志");
        Console.WriteLine("本地偏好、简约浅色与深色、暗黑电竞、首页入口、方案列表、同名方案、应用卡片、WMI 空行过滤、无风扇表方案、内屏档位识别、标题栏提示、长期功耗校验、后台错误记录与错误日志检查通过（模拟数据）");
    }
}
