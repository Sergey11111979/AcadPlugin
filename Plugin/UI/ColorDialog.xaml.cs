using System.Windows;

namespace AcadPlugin.UI
{
    public partial class ColorDialog : Window
    {
        public int Color => int.TryParse(ColorTextBox.Text, out var c) ? c : 0;

        public ColorDialog()
        {
            InitializeComponent();
        }

        private void OnApply(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(ColorTextBox.Text, out var color) || color < 1 || color > 255)
            {
                MessageBox.Show("Введите число от 1 до 255.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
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
