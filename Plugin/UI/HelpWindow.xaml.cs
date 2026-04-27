using System.Windows;

namespace AcadPlugin.UI
{
    public partial class HelpWindow : Window
    {
        public HelpWindow()
        {
            InitializeComponent();
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
