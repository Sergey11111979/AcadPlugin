using System.Windows;
using System.Windows.Controls;

namespace AcadPlugin.UI
{
    public partial class CreateLayerDialog : Window
    {
        public string LayerName => NameTextBox.Text.Trim();
        public int Color => int.TryParse(ColorTextBox.Text, out var c) ? c : 0;

        public CreateLayerDialog()
        {
            InitializeComponent();
            NameTextBox.TextChanged += UpdateInfo;
            ColorTextBox.TextChanged += UpdateInfo;
        }

        private void UpdateInfo(object? sender, TextChangedEventArgs e)
        {
            var name = NameTextBox.Text.Trim();
            var color = int.TryParse(ColorTextBox.Text, out var c) ? c : 0;

            if (!string.IsNullOrWhiteSpace(name))
                InfoText.Text = $"Будет создан слой \"{name}\" (цвет: {color})";
            else
                InfoText.Text = "Введите данные и нажмите «Создать»";
        }

        private void OnCreate(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LayerName))
            {
                MessageBox.Show("Введите имя слоя.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Создать слой \"{LayerName}\" (цвет: {Color})?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                DialogResult = true;
                Close();
            }
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
