using Autodesk.AutoCAD.Runtime;
using AcadPlugin.UI;

namespace AcadPlugin.Commands
{
    public class MenuCommands
    {
        [CommandMethod("МЕНЮСЛОЕВ")]
        public void ShowLayerMenu()
        {
            var window = new LayerMenuWindow();
            window.Show();
        }
    }
}
