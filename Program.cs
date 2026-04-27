using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using Microsoft.Extensions.DependencyInjection;
using AcadPlugin.Infrastructure;
using AcadPlugin.Services;
using AcadPlugin.UI;

namespace AcadPlugin
{
    public class Program : IExtensionApplication
    {
        public void Initialize()
        {
            var services = new ServiceCollection();

            services.AddSingleton<IAcadDatabase, AcadDatabase>();
            services.AddSingleton<ILayerService, LayerService>();

            ServiceLocator.Initialize(services);

            var doc = Application.DocumentManager.MdiActiveDocument;
            doc?.Editor.WriteMessage("\nAcadPlugin загружен. Сервис слоёв готов.\n");

            // Автооткрытие окна меню
            var window = new LayerMenuWindow();
            window.Show();
        }

        public void Terminate()
        {
        }
    }
}
