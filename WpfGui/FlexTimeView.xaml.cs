using System.Windows;

namespace AssimilationSoftware.TimeKeeper.Wpf
{
    /// <summary>
    /// Interaction logic for FlexTimeView.xaml
    /// </summary>
    public partial class FlexTimeView : Window
    {
        public FlexTimeView()
        {
            InitializeComponent();
        }

        private void CloseWindow(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
