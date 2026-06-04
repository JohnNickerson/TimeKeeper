using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Annotations;
using AssimilationSoftware.TimeKeeper.Wpf.Helpers;
using AssimilationSoftware.TimeKeeper.Wpf.Views;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class SearchProjectsViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private readonly ViewModel _api;
        private RelayCommand? _okCommand;
        private RelayCommand? _cancelCommand;
        private string _searchTerms;
        private IEnumerable<string> _searchResults;
        private string _selectedProject;

        public SearchProjectsViewModel(ViewModel api)
        {
            _api = api;
            _searchTerms = "";
            _searchResults = new List<string>();
            _selectedProject = "";
        }

        #region Methods
        [NotifyPropertyChangedInvocator]
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

            // Dependent properties
            switch (propertyName)
            {
                case nameof(SearchTerms):
                    SearchResults = _api.GetAllProjects().Where(p =>
                        SearchTerms.Split([' '], StringSplitOptions.RemoveEmptyEntries).All(s => p.ToLower().Contains(s.ToLower())));
                    break;
            }
        }

        private void OkExecuted()
        {
            Result = true;
            View?.Close();
        }

        private void CancelExecuted()
        {
            Result = false;
            View?.Close();
        }
        #endregion

        #region Commands
        public ICommand OkCommand => _okCommand ?? (_okCommand = new RelayCommand(OkExecuted, () => !string.IsNullOrEmpty(SelectedProject)));

        public ICommand CancelCommand => _cancelCommand ?? (_cancelCommand = new RelayCommand(CancelExecuted));
        #endregion

        #region Properties
        public SearchProjectsView? View { get; set; }
        public bool Result { get; set; }

        public string SelectedProject
        {
            get => _selectedProject;
            set
            {
                if (value == _selectedProject) return;
                _selectedProject = value;
                OnPropertyChanged();
            }
        }

        public string SearchTerms
        {
            get => _searchTerms;
            set
            {
                if (_searchTerms == value) return;
                _searchTerms = value;
                OnPropertyChanged();
            }
        }

        public IEnumerable<string> SearchResults
        {
            get => _searchResults;
            set
            {
                if (_searchResults == value) return;
                _searchResults = value;
                OnPropertyChanged();
            }
        }

        #endregion
    }
}
