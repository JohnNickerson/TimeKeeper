using System.Windows;

namespace AssimilationSoftware.TimeKeeper.Wpf
{
    /// <summary>
    /// Interaction logic for RemainingTimeView.xaml
    /// </summary>
    public partial class RemainingTimeView : Window
    {
        public RemainingTimeView()
        {
            InitializeComponent();
        }

        private void CloseWindow(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
