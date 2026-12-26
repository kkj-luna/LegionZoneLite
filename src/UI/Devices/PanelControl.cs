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
        string detail="内屏接电 165 Hz / 电池 60 Hz，外屏不受影响";
        var control=Btn(autoPanel?"关闭":"开启",()=>{
            if(!autoPanel&&MessageBox.Show(this,"仅当软件运行且电源状态变化时切换内屏：接电 165 Hz，电池 60 Hz。不会立即切换，也不修改外屏。开启前请关闭其他软件的同类功能。","内屏自动刷新率",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            try{
                AppSettings.SaveAutoPanel(!autoPanel);autoPanel=!autoPanel;
                lastSupply=Native.Supply();panelStatus="";Render();
            }catch(Exception ex){MessageBox.Show(this,ex.Message);}
        },autoPanel);
        return SwitchCard("内屏自动刷新率",control,()=>Target?autoPanel:null,()=>!Target?"机型未验证":panelStatus.Length>0?panelStatus:detail);
    }
}
