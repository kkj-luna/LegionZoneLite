using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    Action<bool> ModeTile(Button button,int id,string label){
        var color=ModeColor(id);var inactive=Hex("929AA1");
        button.Tag=id;button.Height=44;button.Margin=new Thickness(0);
        button.Background=Brushes.Transparent;button.FontSize=18;
        System.Windows.Automation.AutomationProperties.SetName(button,label);
        return selected=>{
            button.Foreground=selected?color:inactive;
            button.FontWeight=selected?FontWeights.Bold:FontWeights.Normal;
            button.Content=id==255?(Displayed(Mode)==Extreme?"自定义 · 超能 ▾":"自定义  ▾"):label;
        };
    }
}
