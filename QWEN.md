# QWEN.md — Руководство для AutoCAD Plugin (C#, .NET 8.0, AutoCAD .NET API)

## Назначение

Правила для генерации и модификации кода плагина для **AutoCAD 2024–2026** на **C# / .NET 8.0** с использованием **AutoCAD .NET API**.

Генерируй:
* рабочий код (production-ready)
* безопасный код (Transaction, DocumentLock)
* структурированный код (архитектура слоёв)

---

## 1. Проект

| Параметр | Значение |
|---|---|
| **Имя** | `AcadPlugin` |
| **Целевая платформа** | `net8.0-windows` |
| **Тип вывода** | `Library` (DLL) |
| **UI** | WPF (UseWPF=true) |
| **Nullable** | enabled |
| **ImplicitUsings** | disabled |

### Зависимости

* **AutoCAD.NET** (NuGet 25.1.0) + ссылки на `acmgd.dll` и `acdbmgd.dll` из папки AutoCAD (`$(ACAD)`)
* **Microsoft.Extensions.DependencyInjection** (6.0.0) — DI-контейнер

### Сборка и деплой

```bash
dotnet build          # компиляция
dotnet publish        # публикация
```

После сборки DLL и зависимости (Microsoft.Extensions.*) автоматически копируются в `deploy/` (target `DeployAfterBuild` в `.csproj`).

---

## 2. Структура проекта

```
AcadPlugin/
├── Program.cs                    # IExtensionApplication — инициализация DI
├── AcadPlugin.csproj             # проект: net8.0-windows, WPF, DeployAfterBuild
├── Plugin/
│   ├── Commands/                 # [CommandMethod] — точки входа команд
│   │   ├── LayerCommands.cs      # СОЗДАТЬСЛОЙ, СПИСОКСЛОЕВ, УДАЛИТЬСЛОЙ и др.
│   │   └── MenuCommands.cs       # МЕНЮСЛОЕВ — открывает WPF-окно
│   ├── Services/                 # Бизнес-логика
│   │   ├── ILayerService.cs      # интерфейс CRUD слоёв
│   │   └── LayerService.cs       # реализация с Transaction
│   ├── Infrastructure/           # Абстракции над AutoCAD API
│   │   ├── IAcadDatabase.cs      # интерфейс: Database, Editor, Document
│   │   ├── AcadDatabase.cs       # реализация (MdiActiveDocument)
│   │   └── ServiceLocator.cs     # статический IServiceProvider-хелпер
│   └── UI/                       # WPF-окна (диалоги, меню)
│       ├── LayerMenuWindow       # главное окно управления слоями
│       ├── CreateLayerDialog     # диалог создания слоя
│       └── ColorDialog           # диалог выбора цвета (1–255)
└── deploy/                       # папка деплоя (DLL + зависимости)
```

### Архитектурные слои

| Слой | Назначение | Что можно | Нельзя |
|---|---|---|---|
| **Commands** | Точка входа, `[CommandMethod]` | Вызывать сервисы через `ServiceLocator.Get<T>()` | Бизнес-логика |
| **Services** | Бизнес-логика | Работать с `IAcadDatabase`, транзакции | UI-зависимости |
| **Infrastructure** | Обёртки над AutoCAD API | Предоставлять интерфейсы и реализацию | Бизнес-правила |
| **UI** | WPF-окна | Вызывать сервисы, `DocumentLock()` | Бизнес-логика |

---

## 3. Команды

Команды на русском языке, атрибут `[CommandMethod]`.

```csharp
[CommandMethod("СОЗДАТЬСЛОЙ")]
public void CreateLayer()
{
    var service = ServiceLocator.Get<ILayerService>();
    // логика команды
}
```

### Доступные команды

| Команда | Описание |
|---|---|
| `СОЗДАТЬСЛОЙ` | Создать слой по имени и цвету (CLI) |
| `СПИСОКСЛОЕВ` | Вывести список всех слоёв в командную строку |
| `УДАЛИТЬСЛОЙ` | Удалить слой по имени |
| `ЦВЕТСЛОЯ` | Изменить цвет слоя (CLI) |
| `ВИДИМОСТЬСЛОЯ` | Вкл/Выкл слой (CLI) |
| `ЗАМОРОЗКАСЛОЯ` | Заморозить/Разморозить слой (CLI) |
| `МЕНЮСЛОЕВ` | Открыть WPF-окно управления слоями |

---

## 4. Transaction (обязательно)

Все операции с БД AutoCAD — только внутри `Transaction`:

```csharp
using (var tr = db.TransactionManager.StartTransaction())
{
    var layerTable = tr.GetObject(db.LayerTableId, OpenMode.ForRead) as LayerTable;
    // работа с объектами
    tr.Commit();
}
```

Правила:
* `OpenMode.ForRead` — только чтение
* `OpenMode.ForWrite` — запись/изменение
* Всегда вызывать `tr.Commit()`
* Использовать `using` для автоматического disposal

---

## 5. DocumentLock

При работе из UI (WPF) или из фонового потока — обязательно:

```csharp
using (_acad.Document.LockDocument())
{
    _layerService.CreateLayer(name, color);
}
```

Без `DocumentLock` — исключение `eLockViolation`.

---

## 6. DI / ServiceLocator

Статический ServiceLocator, инициализируется в `Program.Initialize()`:

```csharp
public void Initialize()
{
    var services = new ServiceCollection();
    services.AddSingleton<IAcadDatabase, AcadDatabase>();
    services.AddSingleton<ILayerService, LayerService>();
    ServiceLocator.Initialize(services);
}
```

Получение сервиса:

```csharp
var service = ServiceLocator.Get<ILayerService>();
```

---

## 7. Работа со слоями (ILayerService)

| Метод | Описание |
|---|---|
| `LayerExists(name)` | Проверить существование |
| `GetLayerId(name)` | Получить ObjectId слоя |
| `CreateLayer(name, color)` | Создать слой (цвет по умолчанию: 256 = ByLayer) |
| `SetLayerColor(name, color)` | Изменить цвет (ACI 1–255) |
| `SetLayerVisible(name, visible)` | Вкл/Выкл видимость |
| `FreezeLayer(name, freeze)` | Заморозить/Разморозить |
| `DeleteLayer(name)` | Удалить слой (слой "0" защитить) |
| `SetCurrentLayer(name)` | Установить слой текущим (`Database.Clayer`) |
| `ThawAllLayers()` | Разморозить все + Regen |
| `GetAllLayerNames()` | Список всех имён |

---

## 8. UI (WPF)

### Тёмная тема

| Элемент | Цвет |
|---|---|
| Фон окна | `#1E1E1E` |
| Фон элементов | `#2D2D30` |
| Граница | `#3F3F46` |
| Текст (заголовки) | `#FFFFFF` |
| Текст (подсказки) | `#CCCCCC` |

### Окна

* **LayerMenuWindow** — главное окно, список слоёв + кнопки действий
* **CreateLayerDialog** — ввод имени и цвета
* **ColorDialog** — ввод номера цвета (1–255)

### Правила UI

* Без логики в коде окна — через `ServiceLocator.Get<T>()`
* Всегда `DocumentLock()` при вызове сервисов
* Информационные сообщения через `MessageBox`
* Диалоги подтверждения для деструктивных операций

### OnToggleVisibility (важно)

Метод `OnToggleVisibility` в `LayerMenuWindow.xaml.cs` **не должен** вызывать `_layerService.SetLayerVisible()` — он должен напрямую читать и инвертировать `layerRecord.IsOff` внутри `Transaction` (см. **section 13**).

---

## 9. Русский язык

* Команды AutoCAD на русском
* Строки ввода/вывода на русском (Unicode)
* Сообщения об ошибках на русском

```csharp
layer.Name = "Оси";
ed.WriteMessage("\nОшибка: {ex.Message}");
```

---

## 10. Обработка ошибок

```csharp
try
{
    // код
}
catch (System.Exception ex)
{
    ed.WriteMessage($"\nОшибка: {ex.Message}");
    throw;
}
```

* Сервисы пишут ошибки в редактор AutoCAD и пробрасывают дальше
* UI-слой перехватывает исключения и показывает `MessageBox`
* Командный слой полагается на сервисы

---

## 11. Частые ошибки и решения

| Ошибка | Причина | Решение |
|---|---|---|
| `eLockViolation` | Нет DocumentLock | Обернуть в `using (_acad.Document.LockDocument())` |
| `eNullObjectId` | Неверный ObjectId | Проверять null перед `OpenObject` |
| Изменения не сохраняются | Нет `tr.Commit()` | Всегда вызывать `Commit()` |
| Crash вне Transaction | Работа с БД без транзакции | Всегда использовать `using (var tr = ...)` |
| Слой "0" удалён | Удаление системного слоя | Проверять `name == "0"` перед удалением |

---

## 12. Стиль кода

* Понятные имена на английском (код) и русском (строки ввода)
* Минимум дублирования, выносить общую логику в сервисы
* Комментарии только при необходимости (почему, а не что)
* `using` для всех IDisposable (Transaction, DocumentLock)
* `notnull` constraint на `ServiceLocator.Get<T>()`

---

## 13. Специальные правила

### OnToggleVisibility — только прямой доступ к IsOff

В `LayerMenuWindow.xaml.cs` метод `OnToggleVisibility` **всегда** должен работать с `LayerTableRecord.IsOff` напрямую:

```csharp
private void OnToggleVisibility(object sender, RoutedEventArgs e)
{
    var layerName = LayersListBox.SelectedItem.ToString();
    using (_acad.Document.LockDocument())
    {
        var id = _layerService.GetLayerId(layerName!);
        using (var tr = _acad.Database.TransactionManager.StartTransaction())
        {
            var layerRecord = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
            layerRecord.IsOff = !layerRecord.IsOff;  // инверсия, а не SetLayerVisible
            tr.Commit();
        }
        RefreshLayers();
    }
}
```

**Почему:** Вызов `_layerService.SetLayerVisible(name, true)` всегда включал слой, а не переключал. Прямая работа с `IsOff` гарантирует корректное переключение.

### SetCurrentLayer — через сервис

При установке текущего слоя использовать `_layerService.SetCurrentLayer(name)`, а не обращаться к `Database.Clayer` напрямую.

---

## 14. Приоритеты

1. **Безопасность** — Transaction, DocumentLock, обработка ошибок
2. **Работоспособность** — код должен загружаться и выполняться в AutoCAD
3. **Читаемость** — понятные имена, минимум дублирования
4. **Архитектура** — разделение слоёв, без смешивания UI и логики
