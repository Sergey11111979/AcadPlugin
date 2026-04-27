using System;
using Autodesk.AutoCAD.DatabaseServices;

namespace AcadPlugin.Services
{
    public interface ILayerService
    {
        bool LayerExists(string name);
        ObjectId GetLayerId(string name);
        ObjectId CreateLayer(string name, int color = 256);
        void SetLayerColor(string name, int color);
        void SetLayerVisible(string name, bool visible);
        void FreezeLayer(string name, bool freeze);
        void DeleteLayer(string name);
        void SetCurrentLayer(string name);
        void ThawAllLayers();
        string[] GetAllLayerNames();
    }
}
