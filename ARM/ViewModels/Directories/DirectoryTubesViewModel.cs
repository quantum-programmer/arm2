using ARM.Models;
using ARM.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ARM.ViewModels.Directories
{
    public partial class DirectoryTubesViewModel : ObservableObject
    {
        private readonly PostgresDBService _dbService;
        private readonly IDialogService _dialogService;

        public ObservableCollection<TubeModel> Tubes { get; } = new();

        [ObservableProperty]
        private TubeModel? selectedTube;

        private TubeModel? _addedItem;

        public ICommand LoadCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand CancelCommand { get; }

        public DirectoryTubesViewModel(PostgresDBService dbService, IDialogService? dialogService = null)
        {
            _dbService = dbService;
            _dialogService = dialogService;

            LoadCommand = new AsyncRelayCommand(LoadDataAsync);
            AddCommand = new RelayCommand(OnAdd);
            SaveCommand = new AsyncRelayCommand(OnSaveAsync);
            DeleteCommand = new AsyncRelayCommand(OnDeleteAsync);
            CancelCommand = new RelayCommand(OnCancel);

            LoadCommand.Execute(null);
        }

   


        private async Task LoadDataAsync()
        {
            try
            {
                var tubes = await _dbService.GetTubesAsync();
                Tubes.Clear();

                foreach (var t in tubes)
                    Tubes.Add(t);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка загрузки трубопровода");

                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync(
                        "Ошибка при загрузке трубопровода:\n" + ex.Message);

            }
        }

        private void OnAdd()
        {


            if (_addedItem != null)
                return;

            _addedItem = new TubeModel();
            Tubes.Add(_addedItem);
            SelectedTube = _addedItem;


        }

        private async Task OnSaveAsync()
        {
            try
            {
                foreach (var tube in Tubes)
                {
                    bool isNew = ReferenceEquals(tube, _addedItem) || tube.Tube == 0;

                    if (isNew)
                    {
                        var newId = await _dbService.InsertTubeAsync(tube);
                        if (newId > 0)
                            tube.Tube = (short)newId;
                    }
                    else
                    {
                        await _dbService.UpdateTubeAsync(tube);
                    }
                }

                _addedItem = null;
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка сохранения трубопровода");

                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync(
                        "Ошибка при сохранении трубопровода:\n" + ex.Message);
            }
        }


        private async Task OnDeleteAsync()
        {
            if (SelectedTube == null)
                return;

            try
            {
                await _dbService.DeleteTubeAsync(SelectedTube.Tube);
                Tubes.Remove(SelectedTube);
                SelectedTube = null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка удаления трубопровода");

                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync(
                        "Ошибка при удалении трубопровода:\n" + ex.Message);

            }
        }

        private void OnCancel()
        {
            if (_addedItem != null)
            {
                Tubes.Remove(_addedItem);
                _addedItem = null;
            }
        }
    }
}
