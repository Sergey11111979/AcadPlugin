using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcadPlugin.Infrastructure;
using AcadPlugin.Services;
using AcadPlugin.UI;

namespace AcadPlugin.Commands
{
    public class LayerCommands
    {
        [CommandMethod("СОЗДАТЬСЛОЙ")]
        public void CreateLayer()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var acad = ServiceLocator.Get<IAcadDatabase>();
            var ed = acad.Editor;

            var nameResult = ed.GetString("\nВведите имя слоя: ");

            if (nameResult.Status != PromptStatus.OK)
                return;

            var result = ed.GetString("\nВведите цвет (1-255, 0 = по умолчанию): ");
            int color = 0;
            if (result.Status == PromptStatus.OK && int.TryParse(result.StringResult, out color) && color >= 0 && color <= 255)
            {
                service.CreateLayer(nameResult.StringResult, color);
            }
            else
            {
                service.CreateLayer(nameResult.StringResult);
            }
        }

        [CommandMethod("СПИСОКСЛОЕВ")]
        public void ListLayers()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var acad = ServiceLocator.Get<IAcadDatabase>();
            var ed = acad.Editor;

            var layers = service.GetAllLayerNames();

            if (layers.Length == 0)
            {
                ed.WriteMessage("\nСлои отсутствуют.");
                return;
            }

            ed.WriteMessage($"\n--- Список слоёв ({layers.Length}) ---");
            foreach (var layer in layers)
            {
                ed.WriteMessage($"\n  {layer}");
            }
            ed.WriteMessage("\n---");
        }

        [CommandMethod("УДАЛИТЬСЛОЙ")]
        public void DeleteLayer()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var acad = ServiceLocator.Get<IAcadDatabase>();
            var ed = acad.Editor;

            var result = ed.GetString("\nВведите имя слоя для удаления: ");

            if (result.Status != PromptStatus.OK)
                return;

            service.DeleteLayer(result.StringResult);
        }

        [CommandMethod("ЦВЕТСЛОЯ")]
        public void SetLayerColor()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var acad = ServiceLocator.Get<IAcadDatabase>();
            var ed = acad.Editor;

            var nameResult = ed.GetString("\nВведите имя слоя: ");
            if (nameResult.Status != PromptStatus.OK)
                return;

            var colorResult = ed.GetString("\nВведите новый цвет (1-255): ");
            if (colorResult.Status != PromptStatus.OK || !int.TryParse(colorResult.StringResult, out int color))
            {
                ed.WriteMessage("\nНеверный формат цвета.");
                return;
            }

            service.SetLayerColor(nameResult.StringResult, color);
        }

        [CommandMethod("ВИДИМОСТЬСЛОЯ")]
        public void SetLayerVisibility()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var acad = ServiceLocator.Get<IAcadDatabase>();
            var ed = acad.Editor;

            var nameResult = ed.GetString("\nВведите имя слоя: ");
            if (nameResult.Status != PromptStatus.OK)
                return;

            var opts = new PromptStringOptions("\nВкл/Выкл слой? [Вкл/Выкл]: ");
            opts.Keywords.Add("Вкл");
            opts.Keywords.Add("Выкл");
            opts.Keywords.Default = "Вкл";

            var result = ed.GetString(opts);
            if (result.Status != PromptStatus.OK)
                return;

            service.SetLayerVisible(nameResult.StringResult, result.StringResult == "Вкл");
        }

        [CommandMethod("ЗАМОРОЗКАСЛОЯ")]
        public void FreezeLayer()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var acad = ServiceLocator.Get<IAcadDatabase>();
            var ed = acad.Editor;

            var nameResult = ed.GetString("\nВведите имя слоя: ");
            if (nameResult.Status != PromptStatus.OK)
                return;

            var opts = new PromptStringOptions("Заморозить/Разморозить слой? [Заморозить/Разморозить]: ");
            opts.Keywords.Add("Заморозить");
            opts.Keywords.Add("Разморозить");
            opts.Keywords.Default = "Заморозить";

            var result = ed.GetString(opts);
            if (result.Status != PromptStatus.OK)
                return;

            service.FreezeLayer(nameResult.StringResult, result.StringResult == "Заморозить");
        }

        [CommandMethod("ТЕКУЩИЙСЛОЙ")]
        public void SetCurrentLayer()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var acad = ServiceLocator.Get<IAcadDatabase>();
            var ed = acad.Editor;

            var result = ed.GetString("\nВведите имя слоя для назначения текущим: ");
            if (result.Status != PromptStatus.OK)
                return;

            service.SetCurrentLayer(result.StringResult);
        }

        [CommandMethod("СПРАВКА")]
        public void ShowHelp()
        {
            var help = new HelpWindow();
            help.ShowDialog();
        }
    }
}
