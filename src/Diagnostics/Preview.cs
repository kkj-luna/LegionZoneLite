using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    static IEnumerable<DependencyObject> Descendants(DependencyObject node){
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){
            var child=VisualTreeHelper.GetChild(node,i);yield return child;
            foreach(var item in Descendants(child))yield return item;
        }
    }
    internal void Preview(string folder){
        Directory.CreateDirectory(folder);
        previewDetails=new("DEMO-0001","NVIDIA GeForce RTX 5060 Laptop GPU","3840 × 2160 · 160 Hz","Micron Technology 16 GB / 条 · 5600 MT/s","NVMe SSD (512 GB)","LENOVO  ·  示例主板","Intel Wi-Fi 6E","Realtek High Definition Audio","锂离子电池\n设计容量 80 Wh");
        live=live with{Settings=new(){[Firmware.Pad]=0,[Firmware.WinKey]=0,[Firmware.Lid]=1,[Firmware.Boot]=0},Status="界面预览 · 模拟数据"};
        foreach(var (style,night,name) in new[]{(true,false,"True"),(false,false,"False"),(false,true,"FluentDark")}){
            fluentDark=night;
            if(!style){
                info.Values=[32,68,54];info.Memory="17.3 / 32.0 GB";info.Storage="582.1 / 953.0 GB";info.Disk=61;
                info.Times=Enumerable.Range(0,121).Select(i=>500L*i).ToList();
                for(int n=0;n<3;n++)info.History[n]=info.Times.Select(t=>info.Values[n]+(n==2?2:12)*(Math.Sin(t/1900d+n)+.4*Math.Cos(t/400d))).ToList();
                live=live with{Power="已接电  ·  100%",Cpu="58 °C   风扇 2100 RPM   3860 MHz",Gpu="64 °C   72 W   显存 4.1/8 GB",Settings=new(live.Settings){[Mode]=2,[Display]=0,[Charge]=2,[Machine.WindowsPower]=1}};
            }
            for(int tab=0;tab<4;tab++){
                dark=style;page=tab;Render();var root=(FrameworkElement)Content;root.Measure(new Size(1200,800));root.Arrange(new Rect(0,0,1200,800));root.UpdateLayout();
                var bitmap=new RenderTargetBitmap(1200,800,96,96,PixelFormats.Pbgra32);bitmap.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var file=File.Create(Path.Combine(folder,$"{name}-{page}.png"));encoder.Save(file);
            }
        }
    }
    internal void PreviewModes(string folder){
        System.IO.Directory.CreateDirectory(folder);
        initialized=dark=true;page=0;
        foreach(int id in Parameters.Keys)machine.Bios.ExtremeDefaults[id]=1;
        info.Values=[32,68,54];info.Memory="17.3 / 32.0 GB";info.Storage="582.1 / 953.0 GB";info.Disk=61;
        live=new("58 °C   风扇 2100 RPM   3860 MHz","64 °C   72 W   1875 MHz   显存 4.1/8 GB   风扇 2400 RPM","已接电  ·  100%","","",new(){[Mode]=1,[Display]=0,[Charge]=2,[Pad]=0,[Machine.WindowsPower]=1},"界面预览  ·  使用模拟读数");
        Render();var root=(FrameworkElement)Content;
        foreach(var (id,name) in new[]{(1,"安静"),(2,"均衡"),(3,"野兽"),(Extreme,"自定义")}){
            previewMode=id;RepaintMode();root.Measure(new Size(1280,850));root.Arrange(new Rect(0,0,1280,850));root.UpdateLayout();
            var tiles=Descendants(root).OfType<Button>().Where(b=>b.Tag is int).ToArray();
            if(tiles.Length!=4||tiles.Any(b=>b.ActualWidth<140))throw new InvalidOperationException("模式入口布局异常");
            if(!Descendants(root).OfType<Button>().Any(b=>b.Tag is int key&&key==(id==Extreme?255:id)&&b.Foreground==ModeColor(id)))throw new InvalidOperationException("模式联动异常");
            var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(1280,850,96,96,PixelFormats.Pbgra32);bitmap.Render(root);
            var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using var file=System.IO.File.Create(System.IO.Path.Combine(folder,$"Cockpit-{id}.png"));encoder.Save(file);
        }
    }
}
