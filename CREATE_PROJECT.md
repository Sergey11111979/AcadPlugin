# Руководство по созданию проекта AcadPlugin с нуля

## 1. Подготовка окружения

### Требования

- **Windows 10/11**
- **.NET 8.0 SDK** (`dotnet --version` ≥ 8.0)
- **AutoCAD 2024–2026** (установить в `C:\Program Files\Autodesk\AutoCAD 202X\`)
- **Visual Studio 2022** или **VS Code** + C# Dev Kit

### Проверка

```bash
dotnet --version        # 8.0.x
where dotnet            # путь к SDK
```

---

## 2. Создание проекта

### Команды

```powershell
# Создать папку проекта
mkdir C:\1\44
cd C:\1\44

# Создать библиотеку классов WPF
dotnet new sln -n AcadPlugin
dotnet new classlib -n AcadPlugin -f net8.0-windows
dotnet sln add AcadPlugin/AcadPlugin.csproj
```

### Редактирование `.csproj`

Открыть `AcadPlugin/AcadPlugin.csproj` и заменить содержимое:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0-windows</TargetFramework>
    <OutputType>Library</OutputType>
    <Nullable>enable</Nullable>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>disable</ImplicitUsings>
  </PropertyGroup>

  <!-- Зависимости -->
  <ItemGroup>
    <PackageReference Include="Autocad.NET" Version="25.1.0" />
    <PackageReference Include="Autocad.NET.Core" Version="25.1.0" />
    <PackageReference Include="Autocad.NET.Model" Version="25.1.0" />
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="6.0.0" />
  </ItemGroup>

  <!-- Ссылки на сборки AutoCAD -->
  <PropertyGroup>
    <!-- Заменить на путь к вашей версии AutoCAD -->
    <ACAD>C:\Program Files\Autodesk\AutoCAD 2025</ACAD>
  </PropertyGroup>

  <ItemGroup>
    <Reference Include="acmgd">
      <HintPath>$(ACAD)\acmgd.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="acdbmgd">
      <HintPath>$(ACAD)\acdbmgd.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>

  <!-- Автокопирование в deploy/ -->
  <Target Name="CopyToDeploy" AfterTargets="Build">
    <Copy SourceFiles="$(OutDir)$(AssemblyName).dll"
          DestinationFolder="$(SolutionDir)deploy\" />
  </Target>

</Project>
```

---

## 3. Структура проекта

```
AcadPlugin/
├── Program.cs                    # Tether IExtensionApplication
├── AcadPlugin.csproj
├── AcadPlugin.sln
├── deploy/                       # Готовый DLL для AutoCAD
└── Plugin/
    ├── Commands/
    │   ├── LayerCommands.cs      # CLI-команды AutoCAD
    │   └── MenuCommands.cs       # МЕНЮСЛОЕВ
    ├── Services/
    │   ├── ILayerService.cs      # Интерфейс
    │   └── LayerService.cs       # CRUD слоёв
    ├── Infrastructure/
    │   ├── IAcadDatabase.cs      # Абстракция над AutoCAD API
    │   ├── AcadDatabase.cs       # Реализация
    │   └── ServiceLocator.cs     # Статический DI-хелпер
    └── UI/
        ├── LayerMenuWindow.xaml(.cs)
        ├── CreateLayerDialog.xaml(.cs)
        ├── ColorDialog.xaml(.cs)
        └── HelpWindow.xaml(.cs)
```

### Создание директорий

```powershell
cd C:\1\44
mkdir Plugin\Commands,Plugin\Services,Plugin\Infrastructure,Plugin\UI,deploy
```

---

## 4. Базовые файлы

### `Plugin/Infrastructure/ServiceLocator.cs`

```csharp
using System;
using Microsoft.Extensions.DependencyInjection;

namespace AcadPlugin.Infrastructure
{
    public static class ServiceLocator
    {
        private static IServiceProvider _provider;

        public static void Initialize(IServiceCollection services)
        {
            _provider = services.BuildServiceProvider();
        }

        public static T Get<T>() where T : notnull
        {
            return _provider.GetRequiredService<T>();
        }
    }
}
```

### `Plugin/Infrastructure/IAcadDatabase.cs`

```csharp
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.ApplicationServices;

namespace AcadPlugin.Infrastructure
{
    public interface IAcadDatabase
    {
        Database Database { get; }
        Editor Editor { get; }
        Document Document { get; }
    }
}
```

### `Plugin/Infrastructure/AcadDatabase.cs`

```csharp
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.ApplicationServices;

namespace AcadPlugin.Infrastructure
{
    public class AcadDatabase : IAcadDatabase
    {
        public Database Database => HostApplicationServices.WorkingDatabase;
        public Editor Editor => Application.DocumentManager.MdiActiveDocument?.Editor;
        public Document Document => Application.DocumentManager.MdiActiveDocument;
    }
}
```

### `Program.cs`

```csharp
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using AcadPlugin.Infrastructure;
using AcadPlugin.Services;
using AcadPlugin.UI;

namespace AcadPlugin
{
    public class PluginInitializer : IExtensionApplication
    {
        public void Initialize()
        {
            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddSingleton<IAcadDatabase, AcadDatabase>();
            services.AddSingleton<ILayerService, LayerService>();
            ServiceLocator.Initialize(services);

            // Автооткрытие меню при загрузке
            var window = new LayerMenuWindow();
            window.Show();
        }

        public void Terminate() { }
    }
}
```

---

## 5. Сервисы

### `Plugin/Services/ILayerService.cs`

```csharp
using System.Collections.Generic;

namespace AcadPlugin.Services
{
    public interface ILayerService
    {
        bool LayerExists(string name);
        Autodesk.AutoCAD.DatabaseServices.ObjectId GetLayerId(string name);
        void CreateLayer(string name, int color = 256);
        void SetLayerColor(string name, int color);
        void SetLayerVisible(string name, bool visible);
        void FreezeLayer(string name, bool freeze);
        void DeleteLayer(string name);
        void ThawAllLayers();
        void SetCurrentLayer(string name);
        List<string> GetAllLayerNames();
    }
}
```

### `Plugin/Services/LayerService.cs`

```csharp
using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.ApplicationServices;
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
            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = tr.GetObject(db.LayerTableId, OpenMode.ForRead) as LayerTable;
                return lt.Has[name];
            }
        }

        public ObjectId GetLayerId(string name)
        {
            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = tr.GetObject(db.LayerTableId, OpenMode.ForRead) as LayerTable;
                if (!lt.Has[name])
                    throw new Exception($"Слой '{name}' не найден.");
                return lt[name];
            }
        }

        public void CreateLayer(string name, int color = 256)
        {
            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = tr.GetObject(db.LayerTableId, OpenMode.ForWrite) as LayerTable;
                if (lt.Has[name])
                    throw new Exception($"Слой '{name}' уже существует.");

                var lr = new LayerTableRecord { Name = name };
                lt.AddRecord(lr);
                tr.AddNewlyCreatedDBObject(lr, true);

                if (color > 0 && color < 256)
                    lr.Color = Color.FromColorIndex(ColorMethod.ByAci, color);

                tr.Commit();
            }
        }

        public void SetLayerColor(string name, int color)
        {
            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var id = GetLayerId(name);
                var lr = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
                lr.Color = Color.FromColorIndex(ColorMethod.ByAci, color);
                tr.Commit();
            }
        }

        public void SetLayerVisible(string name, bool visible)
        {
            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var id = GetLayerId(name);
                var lr = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
                lr.IsOff = !visible;
                tr.Commit();
            }
        }

        public void FreezeLayer(string name, bool freeze)
        {
            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var id = GetLayerId(name);
                var lr = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
                lr.IsFrozen = freeze;
                tr.Commit();
            }
        }

        public void DeleteLayer(string name)
        {
            if (name == "0")
                throw new Exception("Слой '0' удалить невозможно.");

            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = tr.GetObject(db.LayerTableId, OpenMode.ForWrite) as LayerTable;
                var id = lt[name];
                lt.Remove(id);
                tr.Commit();
            }
        }

        public void ThawAllLayers()
        {
            var db = _acad.Database;
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = tr.GetObject(db.LayerTableId, OpenMode.ForRead) as LayerTable;
                foreach (var id in lt)
                {
                    var lr = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
                    if (lr.IsFrozen)
                        lr.IsFrozen = false;
                }
                tr.Commit();
            }
            _acad.Editor.Regen();
        }

        public void SetCurrentLayer(string name)
        {
            if (!LayerExists(name))
                throw new Exception($"Слой '{name}' не найден.");

            var db = _acad.Database;
            db.Clayer = GetLayerId(name);
        }

        public List<string> GetAllLayerNames()
        {
            var db = _acad.Database;
            var names = new List<string>();
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var lt = tr.GetObject(db.LayerTableId, OpenMode.ForRead) as LayerTable;
                foreach (var id in lt)
                {
                    var lr = tr.GetObject(id, OpenMode.ForRead) as LayerTableRecord;
                    names.Add(lr.Name);
                }
            }
            return names;
        }
    }
}
```

---

## 6. Команды

### `Plugin/Commands/LayerCommands.cs`

```csharp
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
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var nameResult = ed.GetString("\nИмя слоя: ");
            if (nameResult.Status != PromptStatus.OK) return;

            var colorResult = ed.GetInt32("\nЦвет ACI (1-255, 0=ByLayer): ");
            var color = colorResult?.Value ?? 256;

            service.CreateLayer(nameResult.StringResult, color);
            ed.WriteMessage($"\nСлой '{nameResult.StringResult}' создан.");
        }

        [CommandMethod("СПИСОКСЛОЕВ")]
        public void ListLayers()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var layers = service.GetAllLayerNames();
            ed.WriteMessage("\n--- Слои ---\n");
            foreach (var layer in layers)
                ed.WriteMessage($"  {layer}\n");
            ed.WriteMessage("--- Конец ---\n");
        }

        [CommandMethod("УДАЛИТЬСЛОЙ")]
        public void DeleteLayer()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var result = ed.GetString("\nИмя слоя для удаления: ");
            if (result.Status != PromptStatus.OK) return;

            service.DeleteLayer(result.StringResult);
            ed.WriteMessage($"\nСлой '{result.StringResult}' удалён.");
        }

        [CommandMethod("ЦВЕТСЛОЯ")]
        public void SetLayerColor()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var nameResult = ed.GetString("\nИмя слоя: ");
            if (nameResult.Status != PromptStatus.OK) return;

            var colorResult = ed.GetInt32("\nНовый цвет ACI (1-255): ");
            var color = colorResult?.Value ?? 1;

            service.SetLayerColor(nameResult.StringResult, color);
            ed.WriteMessage($"\nЦвет слоя '{nameResult.StringResult}' изменён на {color}.");
        }

        [CommandMethod("ВИДИМОСТЬСЛОЯ")]
        public void SetLayerVisibility()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var nameResult = ed.GetString("\nИмя слоя: ");
            if (nameResult.Status != PromptStatus.OK) return;

            var visResult = ed.GetString("\nВкл/Выкл: ");
            if (visResult.Status != PromptStatus.OK) return;

            var visible = visResult.StringResult.ToLower() == "вкл";
            service.SetLayerVisible(nameResult.StringResult, visible);
            ed.WriteMessage($"\nВидимость слоя '{nameResult.StringResult}' изменена.");
        }

        [CommandMethod("ЗАМОРОЗКАСЛОЯ")]
        public void FreezeLayer()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var nameResult = ed.GetString("\nИмя слоя: ");
            if (nameResult.Status != PromptStatus.OK) return;

            var frzResult = ed.GetString("\nЗаморозить/Разморозить: ");
            if (frzResult.Status != PromptStatus.OK) return;

            var freeze = frzResult.StringResult.ToLower() == "заморозить";
            service.FreezeLayer(nameResult.StringResult, freeze);
            ed.WriteMessage($"\nСлой '{nameResult.StringResult}' {(freeze ? "заморожен" : "разморожен")}.");
        }

        [CommandMethod("ТЕКУЩИЙСЛОЙ")]
        public void SetCurrentLayer()
        {
            var service = ServiceLocator.Get<ILayerService>();
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var result = ed.GetString("\nИмя слоя для назначения текущим: ");
            if (result.Status != PromptStatus.OK) return;

            service.SetCurrentLayer(result.StringResult);
            ed.WriteMessage($"\nСлой '{result.StringResult}' — текущий.");
        }

        [CommandMethod("СПРАВКА")]
        public void ShowHelp()
        {
            var help = new HelpWindow();
            help.ShowDialog();
        }
    }
}
```

### `Plugin/Commands/MenuCommands.cs`

```csharp
using Autodesk.AutoCAD.Runtime;
using AcadPlugin.UI;

namespace AcadPlugin.Commands
{
    public class MenuCommands
    {
        [CommandMethod("МЕНЮСЛОЕВ")]
        public void OpenLayerMenu()
        {
            var window = new LayerMenuWindow();
            window.Show();
        }
    }
}
```

---

## 7. WPF-окна

### `Plugin/UI/LayerMenuWindow.xaml`

```xml
<Window x:Class="AcadPlugin.UI.LayerMenuWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Управление слоями"
        Width="440" Height="600"
        Background="#1E1E1E">
    <StackPanel Margin="12">
        <TextBlock Text="📐 Слои"
                   FontSize="16" FontWeight="Bold"
                   Foreground="#FFFFFF" Margin="0,0,0,12"/>

        <ListBox x:Name="LayersListBox"
                 Height="120" MaxHeight="120"
                 Background="#2D2D30" Foreground="#CCCCCC"
                 BorderBrush="#3F3F46" Margin="0,0,0,12"/>

        <ScrollViewer MaxHeight="120" VerticalScrollBarVisibility="Auto">
            <StackPanel>
                <Button Content="➕ Создать слой" Height="30" Margin="0,0,0,4"
                        Background="#2E7D32" Foreground="White" Click="OnCreateLayer"/>
                <Button Content="🎨 Цвет слоя" Height="30" Margin="0,0,0,4"
                        Background="#1565C0" Foreground="White" Click="OnSetColor"/>
                <Button Content="👁️ Видимость" Height="30" Margin="0,0,0,4"
                        Background="#6A1B9A" Foreground="White" Click="OnToggleVisibility"/>
                <Button Content="❄️ Заморозить" Height="30" Margin="0,0,0,4"
                        Background="#00838F" Foreground="White" Click="OnFreezeLayer"/>
                <Button Content="☀️ Разморозить все" Height="30" Margin="0,0,0,4"
                        Background="#E65100" Foreground="White" Click="OnThawAll"/>
                <Button Content="🗑️ Удалить слой" Height="30" Margin="0,0,0,4"
                        Background="#C62828" Foreground="White" Click="OnDeleteLayer"/>
                <Button Content="📌 Слой текущим" Height="30" Margin="0,0,0,4"
                        Background="#F9A825" Foreground="#1E1E1E" Click="OnSetCurrentLayer"/>
                <Button Content="🔄 Обновить список" Height="30" Margin="0,0,0,4"
                        Background="#3A3A3A" Foreground="White" Click="OnRefresh"/>
                <Button Content="❓ Справка" Height="30" Margin="0,0,0,0"
                        Background="#1565C0" Foreground="White" Click="OnHelp"/>
            </StackPanel>
        </ScrollViewer>
    </StackPanel>
</Window>
```

### `Plugin/UI/LayerMenuWindow.xaml.cs`

```csharp
using System;
using System.Windows;
using System.Windows.Controls;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AcadPlugin.Infrastructure;
using AcadPlugin.Services;

namespace AcadPlugin.UI
{
    public partial class LayerMenuWindow : Window
    {
        private readonly ILayerService _layerService;
        private readonly IAcadDatabase _acad;

        public LayerMenuWindow()
        {
            InitializeComponent();
            _layerService = ServiceLocator.Get<ILayerService>();
            _acad = ServiceLocator.Get<IAcadDatabase>();
            RefreshLayers();
        }

        private void RefreshLayers()
        {
            try
            {
                var layers = _layerService.GetAllLayerNames();
                LayersListBox.ItemsSource = layers;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnCreateLayer(object sender, RoutedEventArgs e)
        {
            var dialog = new CreateLayerDialog();
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (_acad.Document.LockDocument())
                    {
                        _layerService.CreateLayer(dialog.LayerName, dialog.Color);
                    }
                    RefreshLayers();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnSetColor(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null) return;
            var layerName = LayersListBox.SelectedItem.ToString();

            var dialog = new ColorDialog();
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (_acad.Document.LockDocument())
                    {
                        _layerService.SetLayerColor(layerName!, dialog.Color);
                    }
                    RefreshLayers();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnToggleVisibility(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null) return;
            var layerName = LayersListBox.SelectedItem.ToString();

            try
            {
                var db = _acad.Database;
                using (_acad.Document.LockDocument())
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    var id = _layerService.GetLayerId(layerName!);
                    var lr = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
                    if (lr != null)
                    {
                        lr.IsOff = !lr.IsOff;
                        tr.Commit();
                    }
                }
                RefreshLayers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnFreezeLayer(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null) return;
            var layerName = LayersListBox.SelectedItem.ToString();

            try
            {
                using (_acad.Document.LockDocument())
                {
                    _layerService.FreezeLayer(layerName!, true);
                }
                RefreshLayers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnThawAll(object sender, RoutedEventArgs e)
        {
            try
            {
                using (_acad.Document.LockDocument())
                {
                    _layerService.ThawAllLayers();
                }
                RefreshLayers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnDeleteLayer(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null) return;
            var layerName = LayersListBox.SelectedItem.ToString();

            var result = MessageBox.Show(
                $"Удалить слой '{layerName}'?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (_acad.Document.LockDocument())
                    {
                        _layerService.DeleteLayer(layerName!);
                    }
                    RefreshLayers();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnSetCurrentLayer(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null) return;
            var layerName = LayersListBox.SelectedItem.ToString();

            try
            {
                using (_acad.Document.LockDocument())
                {
                    _layerService.SetCurrentLayer(layerName!);
                }
                RefreshLayers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnRefresh(object sender, RoutedEventArgs e)
        {
            RefreshLayers();
        }

        private void OnHelp(object sender, RoutedEventArgs e)
        {
            var help = new HelpWindow();
            help.Owner = this;
            help.ShowDialog();
        }
    }
}
```

### `Plugin/UI/HelpWindow.xaml`

```xml
<Window x:Class="AcadPlugin.UI.HelpWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Справка" Width="500" Height="550"
        WindowStartupLocation="CenterOwner" ResizeMode="NoResize"
        Background="#1E1E1E">
    <ScrollViewer VerticalScrollBarVisibility="Auto">
        <StackPanel Margin="16">
            <TextBlock Text="📐 AcadPlugin — Справка"
                       FontSize="18" FontWeight="Bold" Foreground="#FFFFFF"
                       Margin="0,0,0,16" HorizontalAlignment="Center"/>

            <TextBlock Text="Команды AutoCAD:" FontSize="14" FontWeight="SemiBold"
                       Foreground="#4CAF50" Margin="0,0,0,8"/>

            <TextBlock Text="СОЗДАТЬСЛОЙ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Создаёт слой по имени и цвету. Цвет ACI 1–255, 0 = ByLayer."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="СПИСОКСЛОЕВ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Выводит список всех слоёв в командную строку."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="УДАЛИТЬСЛОЙ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Удаляет слой по имени. Слой 0 удалить невозможно."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="ЦВЕТСЛОЯ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Изменяет цвет слоя ACI (1–255)."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="ВИДИМОСТЬСЛОЯ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Вкл/Выкл видимость слоя."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="ЗАМОРОЗКАСЛОЯ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Заморозить/Разморозить слой."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="ТЕКУЩИЙСЛОЙ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Назначает слой текущим (Layer-0 для новых объектов)."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="МЕНЮСЛОЕВ" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Открывает графическое окно управления слоями."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>

            <TextBlock Text="СПРАВКА" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
            <TextBlock Text="  Открывает это окно справки."
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,16"/>

            <TextBlock Text="Кнопки окна:" FontSize="14" FontWeight="SemiBold"
                       Foreground="#4CAF50" Margin="0,0,0,8"/>

            <TextBlock Text="➕ Создать слой — ввод имени и цвета"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>
            <TextBlock Text="🎨 Цвет — ввод номера цвета"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>
            <TextBlock Text="👁️ Видимость — переключить видимость"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>
            <TextBlock Text="❄️ Заморозить — заморозить слой"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>
            <TextBlock Text="☀️ Разморозить все — разморозить все + Regen"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>
            <TextBlock Text="🗑️ Удалить — удалить слой (с подтверждением)"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>
            <TextBlock Text="📌 Текущим — назначить текущим"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>
            <TextBlock Text="🔄 Обновить — обновить список"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,4"/>

            <Border BorderBrush="#3F3F46" BorderThickness="0,1,0,0" Margin="0,12,0,8"/>

            <TextBlock Text="Примечание:" FontSize="12" FontWeight="SemiBold"
                       Foreground="#FF9800" Margin="0,0,0,4"/>
            <TextBlock Text="• DocumentLock при работе из UI"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="0,0,0,2"/>
            <TextBlock Text="• Транзакции для всех изменений"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="0,0,0,2"/>
            <TextBlock Text="• Слой '0' защищён от удаления"
                       Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="0,0,0,12"/>

            <Button Content="Закрыть" Width="100" Height="32" HorizontalAlignment="Center"
                    Background="#3A3A3A" Foreground="White" FontSize="12" Click="OnClose"/>
        </StackPanel>
    </ScrollViewer>
</Window>
```

### `Plugin/UI/HelpWindow.xaml.cs`

```csharp
using System.Windows;

namespace AcadPlugin.UI
{
    public partial class HelpWindow : Window
    {
        public HelpWindow() => InitializeComponent();

        private void OnClose(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
```

### `Plugin/UI/CreateLayerDialog.xaml`

```xml
<Window x:Class="AcadPlugin.UI.CreateLayerDialog"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Создать слой" Width="300" Height="200"
        WindowStartupLocation="CenterOwner"
        Background="#1E1E1E">
    <StackPanel Margin="16">
        <TextBlock Text="Имя слоя:" Foreground="#FFFFFF" Margin="0,0,0,4"/>
        <TextBox x:Name="NameTextBox" Background="#2D2D30" Foreground="#CCCCCC"
                 BorderBrush="#3F3F46" Margin="0,0,0,12"/>

        <TextBlock Text="Цвет ACI (1-255, 0=ByLayer):" Foreground="#FFFFFF" Margin="0,0,0,4"/>
        <TextBox x:Name="ColorTextBox" Background="#2D2D30" Foreground="#CCCCCC"
                 BorderBrush="#3F3F46" Margin="0,0,0,16" Text="256"/>

        <Button Content="OK" Width="80" Height="30" HorizontalAlignment="Right"
                Background="#2E7D32" Foreground="White" Margin="0,0,8,0" Click="OnOk"/>
        <Button Content="Отмена" Width="80" Height="30" HorizontalAlignment="Right"
                Background="#3A3A3A" Foreground="White" Click="OnCancel"/>
    </StackPanel>
</Window>
```

### `Plugin/UI/CreateLayerDialog.xaml.cs`

```csharp
using System.Windows;

namespace AcadPlugin.UI
{
    public partial class CreateLayerDialog : Window
    {
        public string LayerName => NameTextBox.Text;
        public int Color => int.TryParse(ColorTextBox.Text, out var c) ? c : 256;

        public CreateLayerDialog() => InitializeComponent();

        private void OnOk(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LayerName))
            {
                MessageBox.Show("Введите имя слоя.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
```

### `Plugin/UI/ColorDialog.xaml`

```xml
<Window x:Class="AcadPlugin.UI.ColorDialog"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Цвет слоя" Width="250" Height="150"
        WindowStartupLocation="CenterOwner"
        Background="#1E1E1E">
    <StackPanel Margin="16">
        <TextBlock Text="Цвет ACI (1–255):" Foreground="#FFFFFF" Margin="0,0,0,8"/>
        <TextBox x:Name="ColorTextBox" Background="#2D2D30" Foreground="#CCCCCC"
                 BorderBrush="#3F3F46" Margin="0,0,0,16" Text="1"/>

        <StackPanel Orientation="Horizontal" HorizontalAlignment="Right">
            <Button Content="OK" Width="80" Height="30"
                    Background="#1565C0" Foreground="White" Margin="0,0,8,0" Click="OnOk"/>
            <Button Content="Отмена" Width="80" Height="30"
                    Background="#3A3A3A" Foreground="White" Click="OnCancel"/>
        </StackPanel>
    </StackPanel>
</Window>
```

### `Plugin/UI/ColorDialog.xaml.cs`

```csharp
using System.Windows;

namespace AcadPlugin.UI
{
    public partial class ColorDialog : Window
    {
        public int Color => int.TryParse(ColorTextBox.Text, out var c) ? c : 1;

        public ColorDialog() => InitializeComponent();

        private void OnOk(object sender, RoutedEventArgs e)
        {
            if (Color < 1 || Color > 255)
            {
                MessageBox.Show("Цвет должен быть 1–255.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
```

---

## 8. Сборка и запуск

### Команды

```powershell
cd C:\1\44
dotnet build
```

### Установка в AutoCAD

1. Скопировать `deploy/AcadPlugin.dll` в папку AutoCAD или указать в `SupportPath`
2. Запустить AutoCAD
3. DLL загрузится автоматически (через `IExtensionApplication.Initialize`)
4. Окно «Управление слоями» откроется автоматически

### Команды AutoCAD

| Команда | Действие |
|---|---|
| `МЕНЮСЛОЕВ` | Открыть окно |
| `СПРАВКА` | Открыть справку |
| `СОЗДАТЬСЛОЙ` | Создать слой |
| `СПИСОКСЛОЕВ` | Список слоёв |
| `УДАЛИТЬСЛОЙ` | Удалить слой |
| `ЦВЕТСЛОЯ` | Изменить цвет |
| `ВИДИМОСТЬСЛОЯ` | Вкл/Выкл |
| `ЗАМОРОЗКАСЛОЯ` | Заморозить/Разморозить |
| `ТЕКУЩИЙСЛОЙ` | Назначить текущим |

---

## 9. Типичные проблемы

| Проблема | Решение |
|---|---|
| DLL не загружается | Проверить `SupportPath` и путь к DLL |
| `eLockViolation` | Обернуть в `DocumentLock()` |
| Изменения не сохраняются | Вызвать `tr.Commit()` |
| Crash при старте | Проверить совместимость AutoCAD (.NET 8.0 требует AutoCAD 2024+) |
| Конфликт версий MSB3277 | Безопасные предупреждения AutoCAD, можно игнорировать |
