using ARM.Models;
using ARM.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Serilog;

namespace ARM.ViewModels.Directories
{
    public partial class DirectoryProductsViewModel : ObservableObject
    {
        private readonly PostgresDBService _dbService;
        private readonly IDialogService? _dialogService;

        public List<LookupItem> FactWProdTypes { get; } = Lookups.FactWProdTypes;
        public List<LookupItem> ProdColors { get; } = Lookups.ProdColors;


        public ICommand AddCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand CancelCommand { get; }

        public DirectoryProductsViewModel(PostgresDBService dbService, IDialogService? dialogService = null)
        {
            _dbService = dbService;
            _dialogService = dialogService;

            Products = new ObservableCollection<ProductModel>();

            AddCommand = new RelayCommand(OnAdd);
            SaveCommand = new AsyncRelayCommand(OnSaveAsync);
            DeleteCommand = new AsyncRelayCommand(OnDeleteAsync);
            CancelCommand = new RelayCommand(OnCancel);

            _ = LoadProductsAsync();
        }

        public ObservableCollection<ProductModel> Products { get; }

        [ObservableProperty]
        private ProductModel selectedProduct;

        private ProductModel _addedItem; // текущая пустая строка при добавлении


        private async Task LoadProductsAsync()
        {
            try
            {
                var products = await _dbService.GetProductsAsync();
                Products.Clear();
                foreach (var p in products)
                {
                    // Инициализируем lookup для каждой строки
                    p.FactWProdTypesLookup = FactWProdTypes;
                    p.ProdColorsLookup = ProdColors;

                    p.ProdColorLookUp = ProdColors.FirstOrDefault(x => x.Id == p.ProdColor)?.Name ?? "";
                    p.LookupFactWProdType = FactWProdTypes.FirstOrDefault(x => x.Id == p.FactW_ProdType)?.Name ?? "";

                    p.OriginalProduct = p.Product;
                    Products.Add(p);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync(ex.Message);
            }
        }
        private void OnAdd()
        {
            if (_addedItem != null)
                return;

            _addedItem = new ProductModel
            {
                // важно: дать списки для ComboBox, чтобы они не были пустыми
                Product = 0,
                FactWProdTypesLookup = FactWProdTypes,
                ProdColorsLookup = ProdColors
            };

            Products.Add(_addedItem);
            SelectedProduct = _addedItem;
        }

                private async Task OnSaveAsync()
                {
                try
                {
                foreach (var item in Products)
                {
                    bool isNew = ReferenceEquals(item, _addedItem) || item.Product == 0;
                        if (isNew)
                    {
                        var newId = await _dbService.InsertProductAsync(item);
                        if (newId > 0)
                            item.Product = item.OriginalProduct = item.Product;
                    }
                    else
                    {
                        await _dbService.UpdateProductAsync(item);
                        item.OriginalProduct = item.Product;
                    }
                }

                _addedItem = null;
                await LoadProductsAsync();

            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка сохранения нефтепродуктов");
                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync("Ошибка сохранения нефтепродуктов:\n" + ex.Message);
            }
        }


        private async Task OnDeleteAsync()
        {
            if (SelectedProduct == null)
                return;

            try
            {
                await _dbService.DeleteProductAsync(SelectedProduct.Product);
                Products.Remove(SelectedProduct);
                SelectedProduct = null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка удаления нефтепродуктов");
                if (_dialogService != null)
                    await _dialogService.ShowErrorAsync("Ошибка удаления нефтепродуктов:\n" + ex.Message);
            }
        }


        private void OnCancel()
        {
            if (_addedItem != null)
            {
                Products.Remove(_addedItem);
                _addedItem = null;
            }
        }

    }
}
