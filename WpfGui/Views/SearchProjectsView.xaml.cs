using System.Windows;

namespace AssimilationSoftware.TimeKeeper.Wpf.Views
{
    /// <summary>
    /// Interaction logic for SearchProjectsView.xaml
    /// </summary>
    public partial class SearchProjectsView : Window
    {
        public SearchProjectsView()
        {
            InitializeComponent();
        }

        private void SearchBoxVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            KeywordSearchBox.Focus();
        }
    }
}
