using WpfUserControl = System.Windows.Controls.UserControl;

namespace MI50FanControl.Views
{
    public partial class SettingsView : WpfUserControl
    {
        private void Support_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var owner = System.Windows.Window.GetWindow(this);
            if (owner is MainWindow main) main.ShowSupport();
        }

        public SettingsView()
        {
            InitializeComponent();
        }
    }
}
