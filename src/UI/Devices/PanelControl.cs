using System.Windows;
using System.Windows.Controls;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    bool autoPanel;
    bool? lastSupply;
    string panelStatus="";
    void InitializePanel(){
        if(!Target)return;
        autoPanel=AppSettings.LoadAutoPanel();
        lastSupply=Native.Supply();
    }
    bool switchingPanel;
    async void CheckSupply(){
        if(!autoPanel||changing||switchingPanel)return;
        if(Native.Supply() is not bool ac)return;
        if(lastSupply.HasValue && lastSupply!=ac){
            switchingPanel=true;
            try{panelStatus=await Task.Run(()=>Panel.Switch(ac));}catch(Exception){panelStatus="内屏状态变化，已跳过";}
            finally{switchingPanel=false;}
        }
        lastSupply=ac;
    }
    UIElement PanelControl(){
        // Read the rates this panel offers instead of assuming 165 Hz. Rendering must not depend on display APIs succeeding.
        Panel.State? panel=null;try{panel=Panel.Inspect();}catch{ }
        string detail=panel==null?"接电时用内屏最高刷新率，电池时用 60 Hz，外屏不受影响":$"内屏接电 {panel.High} Hz / 电池 {panel.Low} Hz，外屏不受影响";
        var control=Btn(autoPanel?"关闭":"开启",()=>{
            if(!autoPanel&&MessageBox.Show(this,"仅当软件运行且电源状态变化时切换内屏："+detail+"。不会立即切换，也不修改外屏。开启前请关闭其他软件的同类功能。","内屏自动刷新率",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            try{
                AppSettings.SaveAutoPanel(!autoPanel);autoPanel=!autoPanel;
                lastSupply=Native.Supply();panelStatus="";Render();
            }catch(Exception ex){MessageBox.Show(this,ex.Message);}
        },autoPanel);
        // Offer the switch only once a switchable panel is present; one that is already on can still be turned off.
        return SwitchCard("内屏自动刷新率",control,()=>!Target?null:autoPanel||panel!=null?autoPanel:null,()=>!Target?"机型未验证":panelStatus.Length>0?panelStatus:autoPanel||panel!=null?detail:"未检测到可切换的内屏（复制模式或仅外接显示器）");
    }
}
