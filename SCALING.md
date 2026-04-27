# Масштабирование проекта AcadPlugin

## 1. Добавление новых CLI-команд

### Шаг 1: Добавить метод в `LayerCommands.cs`

```csharp
[CommandMethod("НОВАЯКОМАНДА")]
public void NewCommand()
{
    var service = ServiceLocator.Get<ILayerService>();
    var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

    var result = ed.GetString("\nПараметр: ");
    if (result.Status != PromptStatus.OK) return;

    service.DoSomething(result.StringResult);
    ed.WriteMessage($"\nГотово: {result.StringResult}");
}
```

### Шаг 2: Обновить `ILayerService.cs`

```csharp
void DoSomething(string parameter);
```

### Шаг 3: Реализовать в `LayerService.cs`

```csharp
public void DoSomething(string parameter)
{
    var db = _acad.Database;
    using (var tr = db.TransactionManager.StartTransaction())
    {
        // логика
        tr.Commit();
    }
}
```

### Шаг 4: Обновить `HelpWindow.xaml` — добавить описание команды

```xml
<TextBlock Text="НОВАЯКОМАНДА" Foreground="#FFD700" FontSize="12" FontWeight="Bold"/>
<TextBlock Text="  Описание действия."
           Foreground="#CCCCCC" FontSize="11" TextWrapping="Wrap" Margin="12,0,0,8"/>
```

---

## 2. Добавление новых WPF-окон

### Структура

```
Plugin/UI/
├── NewDialog.xaml
├── NewDialog.xaml.cs
└── NewServiceWindow.xaml
└── NewServiceWindow.xaml.cs
```

### Пример: диалог массового создания слоёв

**`NewDialog.xaml`**

```xml
<Window x:Class="AcadPlugin.UI.BatchCreateDialog"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Массовое создание" Width="350" Height="300"
        WindowStartupLocation="CenterOwner" Background="#1E1E1E">
    <StackPanel Margin="16">
        <TextBlock Text="Слои через запятую:" Foreground="#FFFFFF" Margin="0,0,0,8"/>
        <TextBox x:Name="NamesTextBox" Background="#2D2D30" Foreground="#CCCCCC"
                 BorderBrush="#3F3F46" TextWrapping="Wrap" AcceptsReturn="True"
                 Height="100" Margin="0,0,0,16"/>

        <StackPanel Orientation="Horizontal" HorizontalAlignment="Right">
            <Button Content="Создать" Width="90" Height="30"
                    Background="#2E7D32" Foreground="White" Margin="0,0,8,0" Click="OnCreate"/>
            <Button Content="Отмена" Width="90" Height="30"
                    Background="#3A3A3A" Foreground="White" Click="OnCancel"/>
        </StackPanel>
    </StackPanel>
</Window>
```

**`NewDialog.xaml.cs`**

```csharp
using System;
using System.Linq;
using System.Windows;
using AcadPlugin.Infrastructure;
using AcadPlugin.Services;

namespace AcadPlugin.UI
{
    public partial class BatchCreateDialog : Window
    {
        public string[] LayerNames => NamesTextBox.Text
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        public BatchCreateDialog() => InitializeComponent();

        private void OnCreate(object sender, RoutedEventArgs e)
        {
            var service = ServiceLocator.Get<ILayerService>();
            try
            {
                using (_acad.Document.LockDocument())
                {
                    foreach (var name in LayerNames)
                        service.CreateLayer(name);
                }
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

## 3. Добавление нового сервиса

### Шаг 1: Интерфейс

```csharp
// Plugin/Services/IDocumentService.cs
public interface IDocumentService
{
    string GetDocumentPath();
    int GetPageCount();
    void PrintToPdf(string outputPath);
}
```

### Шаг 2: Реализация

```csharp
// Plugin/Services/DocumentService.cs
using Autodesk.AutoCAD.ApplicationServices;
using AcadPlugin.Infrastructure;

namespace AcadPlugin.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IAcadDatabase _acad;

        public DocumentService(IAcadDatabase acad) => _acad = acad;

        public string GetDocumentPath() => _acad.Document.Name;
        public int GetPageCount() => throw new NotImplementedException();
        public void PrintToPdf(string outputPath) => throw new NotImplementedException();
    }
}
```

### Шаг 3: Регистрация в DI

```csharp
// Program.cs
services.AddSingleton<IDocumentService, DocumentService>();
```

### Шаг 4: Использование

```csharp
var docService = ServiceLocator.Get<IDocumentService>();
var path = docService.GetDocumentPath();
```

---

## 4. Разделение на модули (Plugin Architecture)

### Структура

```
AcadPlugin/
├── Core/                    # Базовый функционал
│   ├── Services/
│   ├── Infrastructure/
│   └── Commands/
├── Modules/
│   ├── Layers/              # Управление слоями (текущее)
│   ├── Blocks/              # Управление блоками
│   ├── Export/              # Экспорт в PDF/DWG
│   └── Import/              # Импорт данных
└── Program.cs               # Инициализация модулей
```

### Пример: модуль Blocks

**`Modules/Blocks/BlockService.cs`**

```csharp
using Autodesk.AutoCAD.DatabaseServices;
using AcadPlugin.Infrastructure;

namespace AcadPlugin.Modules.Blocks
{
    public class BlockService
    {
        private readonly IAcadDatabase _acad;

        public BlockService(IAcadDatabase acad) => _acad = acad;

        public List<string> GetAllBlockNames()
        {
            var db = _acad.Database;
            var names = new List<string>();
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var bt = tr.GetObject(db.BlockTableId, OpenMode.ForRead) as BlockTable;
                foreach (var id in bt)
                {
                    var block = tr.GetObject(id, OpenMode.ForRead) as BlockTableRecord;
                    if (block != null && !block.IsAnonymous)
                        names.Add(block.Name);
                }
                tr.Commit();
            }
            return names;
        }
    }
}
```

**`Modules/Blocks/BlockCommands.cs`**

```csharp
using Autodesk.AutoCAD.Runtime;
using AcadPlugin.Infrastructure;
using AcadPlugin.Modules.Blocks;

namespace AcadPlugin.Commands
{
    public class BlockCommands
    {
        [CommandMethod("СПИСОКБЛОКОВ")]
        public void ListBlocks()
        {
            var service = new BlockService(ServiceLocator.Get<IAcadDatabase>());
            var ed = ServiceLocator.Get<IAcadDatabase>().Editor;

            var blocks = service.GetAllBlockNames();
            ed.WriteMessage("\n--- Блоки ---\n");
            foreach (var b in blocks)
                ed.WriteMessage($"  {b}\n");
            ed.WriteMessage("--- Конец ---\n");
        }
    }
}
```

### Подключение модуля в DI

```csharp
// Program.cs
services.AddSingleton<AcadPlugin.Modules.Blocks.BlockService>();
```

---

## 5. Конфигурация

### `appsettings.json`

```json
{
  "Plugin": {
    "AutoShowMenu": true,
    "DefaultColor": 256,
    "ProtectedLayers": ["0", "Defpoints", "*"],
    "Theme": {
      "Background": "#1E1E1E",
      "Accent": "#4CAF50"
    }
  }
}
```

### Загрузка конфигурации

```csharp
using Microsoft.Extensions.Configuration;

// Program.cs
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .Build();

var autoShow = configuration.GetValue<bool>("Plugin:AutoShowMenu", true);
```

---

## 6. Тестирование

### Структура тестов

```
AcadPlugin.Tests/
├── LayerServiceTests.cs
├── BlockServiceTests.cs
├── Mocks/
│   ├── MockDatabase.cs
│   └── MockEditor.cs
└── AcadPlugin.Tests.csproj
```

### Пример теста

```csharp
using Xunit;
using AcadPlugin.Services;

public class LayerServiceTests
{
    [Fact]
    public void LayerExists_ReturnsTrue_WhenLayerExists()
    {
        // Arrange
        var db = new MockDatabase();
        var service = new LayerService(db);

        // Act
        var result = service.LayerExists("0");

        // Assert
        Assert.True(result);
    }
}
```

---

## 7. Логи

### NLog.config

```xml
<?xml version="1.0" encoding="utf-8" ?>
<nlog xmlns="http://www.nlog-project.org/schemas/NLog.xsd"
      xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <targets>
    <target name="file" xsi:type="File"
            fileName="${basedir}/logs/log-${shortdate}.txt"
            layout="${longdate} ${uppercase:${level}} ${message}" />
    <target name="console" xsi:type="Console"
            layout="${longdate} ${uppercase:${level}} ${message}" />
  </targets>
  <rules>
    <logger name="*" minlevel="Info" writeTo="file,console" />
  </rules>
</nlog>
```

### Использование

```csharp
using NLog;

public class LayerService
{
    private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

    public void CreateLayer(string name, int color)
    {
        try
        {
            // логика
            _logger.Info($"Слой '{name}' создан.");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"Ошибка создания слоя '{name}'");
            throw;
        }
    }
}
```

---

## 8. Версионирование

### `AssemblyInfo.cs`

```csharp
using System.Reflection;

[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
[assembly: AssemblyInformationalVersion("1.2.0+branch.main")]
```

### Чangelog

```markdown
## [1.2.0] — 2026-04-27
### Добавлено
- Команда СПРАВКА
- Кнопка "❓ Справка" в окне управления слоями
- Поддержка массового создания слоёв

### Исправлено
- CS8602: null-check для LayerTableRecord
```

---

## 9. CI/CD (GitHub Actions)

### `.github/workflows/build.yml`

```yaml
name: Build

on: [push, pull_request]

jobs:
  build:
    runs-on: windows-latest

    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET 8
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Restore
        run: dotnet restore

      - name: Build
        run: dotnet build --no-restore

      - name: Test
        run: dotnet test --no-restore

      - name: Publish
        run: dotnet publish -c Release -o publish

      - name: Upload DLL
        uses: actions/upload-artifact@v4
        with:
          name: AcadPlugin
          path: publish/AcadPlugin.dll
```

---

## 10. Расширение UI

### TabControl для группировки

```xml
<TabControl Background="#1E1E1E" Foreground="#FFFFFF">
    <TabItem Header="Слои">
        <!-- Текущий список слоёв -->
    </TabItem>
    <TabItem Header="Блоки">
        <!-- Список блоков -->
    </TabItem>
    <TabItem Header="Экспорт">
        <!-- Кнопки экспорта -->
    </TabItem>
</TabControl>
```

### UserControls для повторного использования

```
Plugin/UI/Controls/
├── LayerListItem.xaml
├── LayerListItem.xaml.cs
└── ColorPickerButton.xaml
└── ColorPickerButton.xaml.cs
```

**`LayerListItem.xaml`**

```xml
<UserControl x:Class="AcadPlugin.UI.Controls.LayerListItem"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Height="40" Margin="2">
    <Border Background="#2D2D30" BorderBrush="#3F3F46" BorderThickness="1" CornerRadius="4">
        <StackPanel Orientation="Horizontal" VerticalAlignment="Center" Margin="8">
            <Ellipse Width="12" Height="12" Fill="{Binding Color}" Margin="4,0"/>
            <TextBlock Text="{Binding Name}" Foreground="#CCCCCC" VerticalAlignment="Center"/>
        </StackPanel>
    </Border>
</UserControl>
```

---

## 11. Производительность

### Буферизация списка слоёв

```csharp
public class LayerCache
{
    private List<string> _layers;
    private DateTime _lastUpdate;
    private readonly TimeSpan _cacheTtl = TimeSpan.FromSeconds(5);

    public List<string> GetLayers(Func<List<string>> fetch)
    {
        if (_layers == null || DateTime.UtcNow - _lastUpdate > _cacheTtl)
        {
            _layers = fetch();
            _lastUpdate = DateTime.UtcNow;
        }
        return _layers;
    }
}
```

### Асинхронная загрузка

```csharp
private async void RefreshLayersAsync()
{
    IsLoading = true;
    var layers = await Task.Run(() => _layerService.GetAllLayerNames());
    Application.Current.Dispatcher.Invoke(() =>
    {
        LayersListBox.ItemsSource = layers;
        IsLoading = false;
    });
}
```

---

## 12. Чек-лист масштабирования

| Задача | Статус |
|---|---|
| Добавить новый сервис | Интерфейс → Реализация → DI → Использование |
| Добавить новую команду | `[CommandMethod]` → Сервис → HELP |
| Добавить новое окно | XAML → Code-behind → Кнопка вызова |
| Добавить модуль | Папка → Сервисы → Команды → Регистрация DI |
| Добавить конфиг | `appsettings.json` → `IConfiguration` → Использование |
| Добавить тесты | xUnit проект → Mocks → Тесты |
| Добавить логи | NLog → `_logger` → Использование |
| Добавить CI/CD | `.github/workflows` → Push/Pull Request |
| Оптимизировать | Кэш → Async → UserControls |
