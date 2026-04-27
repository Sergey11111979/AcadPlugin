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
                MessageBox.Show($"Ошибка обновления списка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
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
                        RefreshLayers();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка создания слоя", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnSetColor(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите слой из списка.", "Выбор слоя", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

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
                        RefreshLayers();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка изменения цвета", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnToggleVisibility(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите слой из списка.", "Выбор слоя", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var layerName = LayersListBox.SelectedItem.ToString();
            try
            {
                using (_acad.Document.LockDocument())
                {
                    var id = _layerService.GetLayerId(layerName!);
                    using (var tr = _acad.Database.TransactionManager.StartTransaction())
                    {
                        var layerRecord = tr.GetObject(id, OpenMode.ForWrite) as LayerTableRecord;
                        if (layerRecord != null)
                        {
                            layerRecord.IsOff = !layerRecord.IsOff;
                            tr.Commit();
                        }
                    }
                    RefreshLayers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка изменения видимости", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnFreezeLayer(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите слой из списка.", "Выбор слоя", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var layerName = LayersListBox.SelectedItem.ToString();
            try
            {
                using (_acad.Document.LockDocument())
                {
                    _layerService.FreezeLayer(layerName!, true);
                    RefreshLayers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка заморозки слоя", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnThawAllLayers(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Разморозить все слои?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (_acad.Document.LockDocument())
                {
                    _layerService.ThawAllLayers();
                    RefreshLayers();
                }

                MessageBox.Show("Все слои разморожены.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка разморозки слоёв", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnDeleteLayer(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите слой из списка.", "Выбор слоя", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var layerName = LayersListBox.SelectedItem.ToString();
            var result = MessageBox.Show($"Удалить слой \"{layerName}\"?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (_acad.Document.LockDocument())
                    {
                        _layerService.DeleteLayer(layerName!);
                        RefreshLayers();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка удаления слоя", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnRefresh(object sender, RoutedEventArgs e)
        {
            RefreshLayers();
        }

        private void OnSetCurrentLayer(object sender, RoutedEventArgs e)
        {
            if (LayersListBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите слой из списка.", "Выбор слоя", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var layerName = LayersListBox.SelectedItem.ToString();
            try
            {
                using (_acad.Document.LockDocument())
                {
                    _layerService.SetCurrentLayer(layerName!);
                    RefreshLayers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка установки текущего слоя", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnHelp(object sender, RoutedEventArgs e)
        {
            var help = new HelpWindow();
            help.Owner = this;
            help.ShowDialog();
        }
    }
}
