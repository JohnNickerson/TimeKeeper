using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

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
