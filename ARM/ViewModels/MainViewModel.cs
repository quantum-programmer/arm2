using ARM.Models;
using ARM.Services;
using ARM.ViewModels;
using ARM.ViewModels.Directories;
using ARM.Views;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MsBox.Avalonia;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using ARM.Services;
using System.Linq;

namespace ARM.ViewModels;

public partial class MainViewModel : ViewModelBase, IDisposable
{
    [ObservableProperty]
    public ObservableCollection<ARMReport> reports = new();
    public ICommand OpenSettingsViewCommand => new RelayCommand(OpenSettings);
    public ICommand OpenInfoViewCommand => new RelayCommand(OpenInfo);
    public ICommand OpenDirectoryCommand => new AsyncRelayCommand<object>(OpenDirectory);
    public ICommand HiddenMenuEmptyClickCommand { get; }
    private PostModel? _selectedPost;
    private readonly OpcTagModel?[] _previousCellTags = new OpcTagModel?[13];

    //private readonly IDBService _dbService;
    private readonly PostgresDBService _dbService;
    private readonly IOpcService _opcService;
    private readonly ILogger _logger;


    //--- Подключение контекста базы данных ---
    //Сервис уведомлений
    public DbNotificationService notificationService { get; }
    public ObservableCollection<TaskModel> TaskModels => taskViewModel.Tasks;
    public TaskViewModel taskViewModel { get; }
    public ObservableCollection<EventModel> EventModels => eventsViewModel.Events;
    public EventsViewModel eventsViewModel { get; }

    public ObservableCollection<PostGroupModel> AutoCisternGroups { get; } = new();
    public ObservableCollection<PostGroupModel> RailwayCisternGroups { get; } = new();
    public ObservableCollection<PostGroupModel> TRKGroups { get; } = new();
    public ObservableCollection<PostGroupModel> DispenserGroups { get; } = new();
    public ObservableCollection<MenuItemModel> HiddenMenuItems { get; } = new();


    public MainViewModel(PostgresDBService dbService, IOpcService opcService, ILogger logger)
    {
        HiddenMenuEmptyClickCommand = new RelayCommand<MenuItem?>(HiddenMenuEmptyClick);
        _dbService = dbService;
        _opcService = opcService;
        _logger = logger;
        //Инициализиция сервиса уведомлений
        notificationService = new DbNotificationService(_dbService);
        //Инициализация оботображения задач
        taskViewModel = new TaskViewModel(_dbService, notificationService);
        //Инициализация отображения событий
        eventsViewModel = new EventsViewModel(_dbService, notificationService);

        //Запуск сервиса уведомлений в отдельном потоке
        Task.Run(() => notificationService.StartAsync());

        // Запуск OPC сервиса только если он включен в конфиге
        if (_opcService.IsEnabled)
        {
            try
            {
                _opcService.Start();

                // Check if OPC service connected successfully
                if (!_opcService.IsConnected)
                {
                    // Error message would have already been shown by OpcService
                    _logger.Warning("OPC Service failed to connect, but continuing application startup.");
                }
            }
            catch (Exception ex)
            {
                // Use a fire-and-forget approach for showing the error since we're in a constructor
                _ = Task.Run(async () =>
                {
                    if (App.DialogService != null)
                    {
                        await App.DialogService.ShowErrorAsync($"Ошибка запуска OPC сервиса: {ex.Message}");
                    }
                });
            }
        }
        else
        {
            _logger.Information("OPC Service отключен в конфигурации.");
        }

        LoadPostsAsync();
        LoadListReports();

        InitializeHiddenMenu();
    }

    public void Dispose()
    {
        _opcService.Stop();
        if (_opcService is IDisposable disposableOpcService)
        {
            disposableOpcService.Dispose();
        }
    }


    private async void LoadPostsAsync()
    {
        //тест вызова асинхронного режима
        //Debug.WriteLine("LoadPostsAsync started");
        //Thread.Sleep(15000);
        //Debug.WriteLine("LoadPostsAsync stop");
        //return;
        var post123 = await _dbService.LoadPostsAsync();//удалить, оставил для коннекта до создания авторизации пользователя 
        List<PostModel> postList = null;
        try
        {
            postList = await _dbService.GetPostsAsync();
        }
        catch (Exception ex)
        {
            await App.DialogService.ShowErrorAsync($"Ошибка при загрузке постов: {ex.Message}");
        }
        if (postList != null)
        {
            AutoCisternGroups.Clear();
            RailwayCisternGroups.Clear();
            TRKGroups.Clear();
            DispenserGroups.Clear();

            var autoCisternGroups = postList
                .Where(p => p.MachineType == 0)
                .GroupBy(p => p.Side)
                .Select(g => new PostGroupModel
                {
                    Side = (int)g.Key,
                    Posts = new ObservableCollection<PostModel>(
                        g.Select(post =>
                        {
                            post.SelectPostCommand = new RelayCommand(() =>
                            {
                                if (SelectedPost != null)
                                    SelectedPost.IsSelected = false;

                                SelectedPost = post;
                                post.IsSelected = true;
                            });
                            return post;
                        }))
                }).ToList();

            var railwayCisternGroups = postList
                .Where(p => p.MachineType == 1)
                .GroupBy(p => p.Side)
                .Select(g => new PostGroupModel
                {
                    Side = (int)g.Key,
                    Posts = new ObservableCollection<PostModel>(
                        g.Select(post =>
                        {
                            post.SelectPostCommand = new RelayCommand(() =>
                            {
                                if (SelectedPost != null)
                                    SelectedPost.IsSelected = false;

                                SelectedPost = post;
                                post.IsSelected = true;
                            });
                            return post;
                        }))
                }).ToList();

            var trkGroups = postList
                 .Where(p => p.MachineType == 2)
                 .GroupBy(p => p.Side)
                 .Select(g => new PostGroupModel
                 {
                     Side = (int)g.Key,
                     Posts = new ObservableCollection<PostModel>(
                         g.Select(post =>
                         {
                             post.SelectPostCommand = new RelayCommand(() =>
                             {
                                 if (SelectedPost != null)
                                     SelectedPost.IsSelected = false;

                                 SelectedPost = post;
                                 post.IsSelected = true;
                             });
                             return post;
                         }))
                 }).ToList();

            var dispenserGroups = postList
                .Where(p => p.MachineType == 3)
                .GroupBy(p => p.Side)
                .Select(g => new PostGroupModel
                {
                    Side = (int)g.Key,
                    Posts = new ObservableCollection<PostModel>(
                        g.Select(post =>
                        {
                            post.SelectPostCommand = new RelayCommand(() =>
                            {
                                if (SelectedPost != null)
                                    SelectedPost.IsSelected = false;

                                SelectedPost = post;
                                post.IsSelected = true;
                            });
                            return post;
                        }))
                }).ToList();

            foreach (var group in autoCisternGroups)
                AutoCisternGroups.Add(group);

            foreach (var group in railwayCisternGroups)
                RailwayCisternGroups.Add(group);

            foreach (var group in trkGroups)
                TRKGroups.Add(group);

            foreach (var group in dispenserGroups)
                DispenserGroups.Add(group);
        }
    }
    // async + void бесполезная catch (Exception ex) уйдет в никуда
    private async void LoadListReports()
    {
        try
        {
            var reportsFromDb = (await _dbService.GetAllReportsAsync())
                ?.Where(r => r != null)
                .ToList() ?? new List<ARMReport>();

            foreach (var report in reportsFromDb)
            {
                var currentReport = report;
                currentReport.OpenCommand = new AsyncRelayCommand(() => OpenReport(currentReport));
            }

            Reports = new ObservableCollection<ARMReport>(reportsFromDb);
            Log.Information("Отчеты успешно загружены из базы данных");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка при загрузке отчетов из базы данных");
        }
    }

    public PostModel? SelectedPost
    {
        get => _selectedPost;
        set
        {
            // Unsubscribe from previous post's CellTags
            for (int i = 0; i < 13; i++)
            {
                if (_previousCellTags[i] != null)
                {
                    _previousCellTags[i]!.PropertyChanged -= OnCellTagPropertyChanged;
                    _previousCellTags[i] = null;
                }
            }

            SetProperty(ref _selectedPost, value);

            // Subscribe to new post's CellTags
            if (value != null)
            {
                for (int i = 0; i < 13; i++)
                {
                    _previousCellTags[i] = value.CellTags[i];
                    value.CellTags[i].PropertyChanged += OnCellTagPropertyChanged;
                }
            }

            // Notify all cell value properties
            for (int i = 0; i < 13; i++)
            {
                OnPropertyChanged($"CellValue{i}");
            }
        }
    }

    public string SelectedPostNumber => SelectedPost?.Post.ToString() ?? "N/A";

    // Свойства для 13 ячеек
    public string CellValue0 => SelectedPost?.CellTags[0]?.Value ?? "";
    public string CellValue1 => SelectedPost?.CellTags[1]?.Value ?? "";
    public string CellValue2 => SelectedPost?.CellTags[2]?.Value ?? "";
    public string CellValue3 => SelectedPost?.CellTags[3]?.Value ?? "";
    public string CellValue4 => SelectedPost?.CellTags[4]?.Value ?? "";
    public string CellValue5 => SelectedPost?.CellTags[5]?.Value ?? "";
    public string CellValue6 => SelectedPost?.CellTags[6]?.Value ?? "";
    public string CellValue7 => SelectedPost?.CellTags[7]?.Value ?? "";
    public string CellValue8 => SelectedPost?.CellTags[8]?.Value ?? "";
    public string CellValue9 => SelectedPost?.CellTags[9]?.Value ?? "";
    public string CellValue10 => SelectedPost?.CellTags[10]?.Value ?? "";
    public string CellValue11 => SelectedPost?.CellTags[11]?.Value ?? "";
    public string CellValue12 => SelectedPost?.CellTags[12]?.Value ?? "";

    private void OnCellTagPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OpcTagModel.Value) && sender is OpcTagModel tag)
        {
            // Find which cell this tag belongs to
            if (SelectedPost != null)
            {
                for (int i = 0; i < 13; i++)
                {
                    if (ReferenceEquals(SelectedPost.CellTags[i], tag))
                    {
                        _logger.Information($"Cell {i} value changed: {tag.Value}");
                        OnPropertyChanged($"CellValue{i}");
                        break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Устанавливает тег для ячейки и регистрирует его в OPC сервисе
    /// </summary>
    /// <param name="cellIndex">Индекс ячейки (0-12)</param>
    /// <param name="tagSuffix">Суффикс тега из menu.json</param>
    public void SetCellTag(int cellIndex, string tagSuffix)
    {
        if (SelectedPost == null || cellIndex < 0 || cellIndex >= 13) return;

        SelectedPost.SetCellTag(cellIndex, tagSuffix);

        var cellTag = SelectedPost.CellTags[cellIndex];
        if (!string.IsNullOrEmpty(cellTag.TagName))
        {
            _opcService.RegisterTag(cellTag);
            _logger.Information($"Registered cell {cellIndex} tag: {cellTag.TagName}");
        }

        OnPropertyChanged($"CellValue{cellIndex}");
    }

    public IRelayCommand<PostModel> SelectPostCommand => new RelayCommand<PostModel>(post => SelectedPost = post);


    private async void OpenSettings()
    {
        var window = (Application.Current.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        var modal = new SettingsView { DataContext = new SettingsViewModel() };
        await modal.ShowDialog(window);
    }
    
    private void OpenInfo()
    {
        var window = (Application.Current.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        var modal = new InfoPageView { DataContext = new InfoPageViewModel() };
        modal.ShowDialog(window);
    }

    private async Task OpenDirectory(object parameter)
    {
        if (parameter is string directoryName)
        {
            var window = (Application.Current.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

            var modal = new DirectoryMainView(_dbService, directoryName);

            await modal.ShowDialog(window);

            LoadPostsAsync(); // Обновляем данные после закрытия окна
        }
    }

    private async Task OpenReport(ARMReport? report)
    {
        if (report == null)
            return;

        string arguments = $"cmd=show id={report.ARMReportID}";

        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = @"RDesigner\RDesigner.exe",
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();

            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            Log.Information($"RDesigner запущен с параметрами: {arguments}");
            Log.Information($"Вывод: {output}");

            if (!string.IsNullOrEmpty(error))
                Log.Warning($"Ошибки: {error}");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка при запуске RDesigner.exe");
            var box = MessageBoxManager.GetMessageBoxStandard(
                "Ошибка", $"Не удалось запустить RDesigner.exe: {ex.Message}");
            await box.ShowAsync();
        }
    }

    [RelayCommand]
    private void HiddenButtonClick(Button? button)
    {
        if (button?.ContextMenu is not { } menu)
        {
            return;
        }

        button.Classes.Add("menu-open");
        menu.Tag = button;

        void OnMenuClosed(object? _, RoutedEventArgs args)
        {
            menu.Closed -= OnMenuClosed;
            button.Classes.Remove("menu-open");
        }

        menu.Closed += OnMenuClosed;
        menu.Open(button);
    }

    [RelayCommand]
    private void HiddenMenuItemClick(MenuItem? menuItem)
    {
        if (!TryResolveMenuContext(menuItem, out var contextMenu, out var button) || contextMenu is null || button is null)
        {
            return;
        }

        contextMenu.Close();

        button.Classes.Add("shown");
        button.Classes.Remove("menu-open");
        button.ClearValue(Button.OpacityProperty);

        UpdateSiblingTextBoxes(button, show: true);

        // Получаем TagName из выбранного пункта меню
        var menuItemModel = menuItem.DataContext as MenuItemModel;
        var tagSuffix = menuItemModel?.TagName;

        _logger.Information($"HiddenMenuItemClick: TagName={tagSuffix}, ButtonTag={button.Tag}, ButtonTagType={button.Tag?.GetType().Name}");

        // Получаем индекс ячейки из Tag кнопки (может быть int или string)
        int? cellIndex = button.Tag switch
        {
            int i => i,
            string s when int.TryParse(s, out var parsed) => parsed,
            _ => null
        };

        if (cellIndex.HasValue && !string.IsNullOrEmpty(tagSuffix))
        {
            SetCellTag(cellIndex.Value, tagSuffix);
            _logger.Information($"Cell {cellIndex.Value} set to tag: {tagSuffix}");
        }
        else
        {
            _logger.Warning($"Could not set cell tag: cellIndex={cellIndex}, tagSuffix={tagSuffix}");
        }
    }

    private void HiddenMenuEmptyClick(MenuItem? menuItem)
    {
        if (!TryResolveMenuContext(menuItem, out var contextMenu, out var button) || contextMenu is null || button is null)
        {
            return;
        }

        contextMenu.Close();

        button.Classes.Remove("shown");
        button.Classes.Remove("menu-open");
        button.ClearValue(Button.OpacityProperty);

        UpdateSiblingTextBoxes(button, show: false);

        // Очищаем тег ячейки (Tag может быть int или string)
        int? cellIndex = button.Tag switch
        {
            int i => i,
            string s when int.TryParse(s, out var parsed) => parsed,
            _ => null
        };

        if (cellIndex.HasValue)
        {
            SetCellTag(cellIndex.Value, "");
            _logger.Information($"Cell {cellIndex.Value} cleared");
        }
    }

    private async Task LoadHiddenMenuFromJson()
    {
        try
        {
            var jsonFileName = "menu.json";
            var jsonFilePath = Path.Combine(AppContext.BaseDirectory, jsonFileName); // Получаем путь к файлу в директории приложения

            if (!File.Exists(jsonFilePath))
            {
                Log.Warning($"Файл меню не найден по пути: {jsonFilePath}");
                return;
            }

            var jsonContent = await File.ReadAllTextAsync(jsonFilePath);
            var menuItems = JsonSerializer.Deserialize<ObservableCollection<MenuItemModel>>(jsonContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (menuItems != null)
            {
                foreach (var item in menuItems)
                {
                    SetCommands(item);
                    HiddenMenuItems.Add(item);
                }
                Log.Information("Меню успешно загружено из JSON файла.");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка при загрузке меню из JSON файла.");
        }
    }

    private void SetCommands(MenuItemModel menuItem)
    {
        if (menuItem.TagName == "EmptyClick")
        {
            menuItem.Command = HiddenMenuEmptyClickCommand;
        }
        else if (menuItem.TagName != null) // Предполагаем, что остальные пункты используют HiddenMenuItemClickCommand
        {
            menuItem.Command = HiddenMenuItemClickCommand;
        }

        if (menuItem.Items != null)
        {
            foreach (var subItem in menuItem.Items)
            {
                SetCommands(subItem);
            }
        }
    }
    
    private async void InitializeHiddenMenu()
    {
        HiddenMenuItems.Clear();
        await LoadHiddenMenuFromJson();
    }

    public void HiddenButtonPointerEntered(PointerEventArgs e)
    {
        if (e.Source is Button button && button.Classes.Contains("hidden-button") && !button.Classes.Contains("shown"))
        {
            button.ClearValue(Button.OpacityProperty);
        }
    }

    private static bool TryResolveMenuContext(MenuItem? menuItem, out ContextMenu? contextMenu, out Button? button)
    {
        contextMenu = null;
        button = null;

        if (menuItem is null)
        {
            return false;
        }

        contextMenu = menuItem.GetLogicalAncestors().OfType<ContextMenu>().FirstOrDefault()
                       ?? menuItem.GetVisualAncestors().OfType<ContextMenu>().FirstOrDefault();

        if ((contextMenu?.Tag ?? contextMenu?.PlacementTarget) is Button resolvedButton)
        {
            button = resolvedButton;
            return true;
        }

        return false;
    }

    private static void UpdateSiblingTextBoxes(Button button, bool show)
    {
        var parent = button.GetLogicalParent();
        if (parent is null)
        {
            return;
        }

        var updatedCount = 0;
        foreach (var sibling in parent.GetLogicalChildren()
                                      .SkipWhile(child => !ReferenceEquals(child, button))
                                      .Skip(1))
        {
            if (sibling is not TextBox siblingTextBox)
            {
                continue;
            }

            if (show)
            {
                siblingTextBox.Classes.Add("shown");
                siblingTextBox.IsHitTestVisible = true;
                siblingTextBox.Opacity = 1;
            }
            else
            {
                siblingTextBox.Classes.Remove("shown");
                siblingTextBox.IsHitTestVisible = false;
                siblingTextBox.Opacity = 0;
            }

            if (++updatedCount >= 2)
            {
                break;
            }
        }
    }

}

