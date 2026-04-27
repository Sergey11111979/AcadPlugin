using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcadPlugin.Infrastructure;

namespace AcadPlugin.Services
{
    public class LayerService : ILayerService
    {
        private readonly IAcadDatabase _acad;

        public LayerService(IAcadDatabase acad)
        {
            _acad = acad;
        }

        public bool LayerExists(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;
                    var exists = layerTable?.Has(name) ?? false;
                    return exists;
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка проверки слоя \"{name}\": {ex.Message}");
                return false;
            }
        }

        public ObjectId GetLayerId(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;

                    if (layerTable == null || !layerTable.Has(name))
                        throw new InvalidOperationException($"Слой \"{name}\" не найден.");

                    var layerId = layerTable[name];
                    return layerId;
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка получения слоя \"{name}\": {ex.Message}");
                throw;
            }
        }

        public ObjectId CreateLayer(string name, int color = 256)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForWrite) as LayerTable;

                    if (layerTable == null)
                        throw new InvalidOperationException("Не удалось получить LayerTable.");

                    if (layerTable.Has(name))
                    {
                        _acad.Editor.WriteMessage($"\nСлой \"{name}\" уже существует.");
                        return layerTable[name];
                    }

                    var layerTableRecord = new LayerTableRecord
                    {
                        Name = name,
                        Color = Color.FromColorIndex(ColorMethod.ByAci, (short)color)
                    };

                    layerTable.Add(layerTableRecord);
                    tr.AddNewlyCreatedDBObject(layerTableRecord, true);
                    tr.Commit();

                    _acad.Editor.WriteMessage($"\nСлой \"{name}\" создан (цвет: {color}).");
                    return layerTableRecord.ObjectId;
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка создания слоя \"{name}\": {ex.Message}");
                throw;
            }
        }

        public void SetLayerColor(string name, int color)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;

                    if (layerTable == null || !layerTable.Has(name))
                        throw new InvalidOperationException($"Слой \"{name}\" не найден.");

                    var layerId = layerTable[name];
                    var layerRecord = tr.GetObject(layerId, OpenMode.ForWrite) as LayerTableRecord;

                    if (layerRecord == null)
                        throw new InvalidOperationException($"Не удалось получить слой \"{name}\".");

                    layerRecord.Color = Color.FromColorIndex(ColorMethod.ByAci, (short)color);
                    tr.Commit();

                    _acad.Editor.WriteMessage($"\nЦвет слоя \"{name}\" изменён на {color}.");
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка изменения цвета слоя \"{name}\": {ex.Message}");
                throw;
            }
        }

        public void SetLayerVisible(string name, bool visible)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;

                    if (layerTable == null || !layerTable.Has(name))
                        throw new InvalidOperationException($"Слой \"{name}\" не найден.");

                    var layerId = layerTable[name];
                    var layerRecord = tr.GetObject(layerId, OpenMode.ForWrite) as LayerTableRecord;

                    if (layerRecord == null)
                        throw new InvalidOperationException($"Не удалось получить слой \"{name}\".");

                    layerRecord.IsOff = !visible;
                    tr.Commit();

                    _acad.Editor.WriteMessage($"\nСлой \"{name}\" {(visible ? "включён" : "выключён")}.");
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка изменения видимости слоя \"{name}\": {ex.Message}");
                throw;
            }
        }

        public void FreezeLayer(string name, bool freeze)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;

                    if (layerTable == null || !layerTable.Has(name))
                        throw new InvalidOperationException($"Слой \"{name}\" не найден.");

                    var layerId = layerTable[name];
                    var layerRecord = tr.GetObject(layerId, OpenMode.ForWrite) as LayerTableRecord;

                    if (layerRecord == null)
                        throw new InvalidOperationException($"Не удалось получить слой \"{name}\".");

                    layerRecord.IsFrozen = freeze;
                    tr.Commit();

                    _acad.Editor.WriteMessage($"\nСлой \"{name}\" {(freeze ? "заморожен" : "разморожен")}.");
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка заморозки слоя \"{name}\": {ex.Message}");
                throw;
            }
        }

        public void DeleteLayer(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            if (name == "0")
            {
                _acad.Editor.WriteMessage($"\nСлой \"0\" нельзя удалить.");
                return;
            }

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForWrite) as LayerTable;

                    if (layerTable == null || !layerTable.Has(name))
                        throw new InvalidOperationException($"Слой \"{name}\" не найден.");

                    var layerId = layerTable[name];
                    var layerRecord = tr.GetObject(layerId, OpenMode.ForWrite) as LayerTableRecord;

                    if (layerRecord == null)
                        throw new InvalidOperationException($"Не удалось получить слой \"{name}\".");

                    layerRecord.Erase();
                    tr.Commit();

                    _acad.Editor.WriteMessage($"\nСлой \"{name}\" удалён.");
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка удаления слоя \"{name}\": {ex.Message}");
                throw;
            }
        }

        public void SetCurrentLayer(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя слоя не может быть пустым.", nameof(name));

            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;

                    if (layerTable == null || !layerTable.Has(name))
                        throw new InvalidOperationException($"Слой \"{name}\" не найден.");

                    var layerId = layerTable[name];
                    _acad.Database.Clayer = layerId;
                    tr.Commit();

                    _acad.Editor.WriteMessage($"\nСлой \"{name}\" установлен как текущий.");
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка установки текущего слоя \"{name}\": {ex.Message}");
                throw;
            }
        }

        public void ThawAllLayers()
        {
            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;

                    if (layerTable == null)
                        throw new InvalidOperationException("Не удалось получить LayerTable.");

                    int count = 0;
                    foreach (ObjectId id in layerTable)
                    {
                        var layerRecord = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
                        if (layerRecord != null && !layerRecord.IsErased && layerRecord.IsFrozen)
                        {
                            layerRecord.IsFrozen = false;
                            count++;
                        }
                    }

                    tr.Commit();
                    _acad.Editor.WriteMessage($"\nРазморожено слоёв: {count}.");
                    _acad.Editor.Regen();
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка разморозки слоёв: {ex.Message}");
                throw;
            }
        }

        public string[] GetAllLayerNames()
        {
            try
            {
                using (var tr = _acad.Database.TransactionManager.StartTransaction())
                {
                    var layerTable = tr.GetObject(_acad.Database.LayerTableId, OpenMode.ForRead) as LayerTable;

                    if (layerTable == null)
                        throw new InvalidOperationException("Не удалось получить LayerTable.");

                    var names = new List<string>();
                    foreach (ObjectId id in layerTable)
                    {
                        var layerRecord = tr.GetObject(id, OpenMode.ForRead) as LayerTableRecord;
                        if (layerRecord != null && !layerRecord.IsErased)
                            names.Add(layerRecord.Name);
                    }

                    return names.ToArray();
                }
            }
            catch (System.Exception ex)
            {
                _acad.Editor.WriteMessage($"\nОшибка получения списка слоёв: {ex.Message}");
                return Array.Empty<string>();
            }
        }
    }
}
