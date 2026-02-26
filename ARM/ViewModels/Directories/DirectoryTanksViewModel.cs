using ARM.Models;
using ARM.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ARM.ViewModels.Directories
{
    public partial class DirectoryTanksViewModel : ObservableObject
    {
        private readonly PostgresDBService _dbService;
        private readonly IDialogService _dialogService;

        public ObservableCollection<TankModel> Tanks { get; } = new();
        public List<ProductModel> Products { get; private set; } = new();

        private TankModel? _selectedTank;
        public TankModel? SelectedTank
        {
            get => _selectedTank;
            set => SetProperty(ref _selectedTank, value);
        }

        private TankModel? _addedItem;

        public ICommand AddCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand CancelCommand { get; }

        public DirectoryTanksViewModel(PostgresDBService dbService, IDialogService? dialogService = null)
        {
            _dbService = dbService;
            _dialogService = dialogService;

            AddCommand = new RelayCommand(OnAdd);
            SaveCommand = new AsyncRelayCommand(OnSaveAsync);
            DeleteCommand = new AsyncRelayCommand(OnDeleteAsync);
            CancelCommand = new RelayCommand(OnCancel);

            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                Products = await _dbService.GetProductsAsync(); // список ProductModel
                var tanks = await _dbService.GetTanksAsync();

                Tanks.Clear();
                foreach (var t in tanks)
                {
                    // назначаем один и тот же список продуктов каждой строке
                    t.ProductsLookup = Products;
                    // синхронизация LookupProduct произойдёт в сеттере ProductsLookup
                    Tanks.Add(t);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка загрузки резервуаров");

                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync(
                        "Ошибка загрузки резервуаров:\n" + ex.Message);
            }
        }

        private void OnAdd()
        {
            if (_addedItem != null) return;

            _addedItem = new TankModel
            {
                Tank = 0,
                Point = 0,
                Product = null,
                Name = "",
                MaxH = null,
                LevelSensAddres = null,
                OriginalTank = 0
            };

            _addedItem = new TankModel { ProductsLookup = Products };
            Tanks.Add(_addedItem);
            SelectedTank = _addedItem;
        }

        private async Task OnSaveAsync()
        {
            try
            {
                foreach (var tank in Tanks)
                {
                    bool isNew = ReferenceEquals(tank, _addedItem) || tank.Tank == 0;

                    if (isNew)
                    {
                        var newId = await _dbService.InsertTankAsync(tank);
                        if (newId > 0)
                        {
                            tank.Tank = (short)newId;
                            tank.OriginalTank = tank.Tank;
                        }
                    }
                    else
                    {
                        await _dbService.UpdateTankAsync(tank);
                        tank.OriginalTank = tank.Tank;
                    }
                }

                _addedItem = null;
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка сохранения резервуаров");

                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync(
                        "Ошибка при сохранении резервуаров:\n" + ex.Message);
            }
        }


        private async Task OnDeleteAsync()
        {
            if (SelectedTank == null)
                return;

            try
            {
                await _dbService.DeleteTankAsync(SelectedTank.Tank);
                Tanks.Remove(SelectedTank);
                SelectedTank = null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка удаления резервуара");

                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync(
                        "Ошибка удаления резервуара:\n" + ex.Message);
            }
        }

        private void OnCancel()
        {
            if (_addedItem != null)
            {
                Tanks.Remove(_addedItem);
                _addedItem = null;
            }
        }
    }
    }
