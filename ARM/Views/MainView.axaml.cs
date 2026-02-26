using ARM.ViewModels;
using ARM.Services;
using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using ARM.Models;

namespace ARM.Views;

public partial class MainView : UserControl
{
    private PostgresDBService? _dbService;
    private bool _isLoaded = false;
    
    // Ссылки на RowDefinitions и ColumnDefinitions
    private RowDefinition? _mnemoRow;
    private RowDefinition? _bottomRow;
    private ColumnDefinition? _leftColumn;
    private ColumnDefinition? _rightColumn;
    private RowDefinition? _tasksRow;
    private RowDefinition? _eventsRow;

    public MainView()
    {
        InitializeComponent();
        AddHandler(Button.PointerEnteredEvent,
            (_, e) => (DataContext as MainViewModel)?.HiddenButtonPointerEntered(e),
            RoutingStrategies.Tunnel);
        
        Loaded += MainView_Loaded;
    }

    private async void MainView_Loaded(object? sender, RoutedEventArgs e)
    {
        if (_isLoaded) return;
        _isLoaded = true;

        // Получаем ссылки на элементы Grid
        var mainGrid = this.FindControl<Grid>("MainGrid");
        var rightPanelGrid = this.FindControl<Grid>("RightPanelGrid");
        
        if (mainGrid != null)
        {
            _mnemoRow = mainGrid.RowDefinitions[2];      // Row index 2 (мнемосхемы)
            _bottomRow = mainGrid.RowDefinitions[4];     // Row index 4 (нижняя часть)
            _leftColumn = mainGrid.ColumnDefinitions[0]; // Column index 0 (левая)
            _rightColumn = mainGrid.ColumnDefinitions[2]; // Column index 2 (правая)
        }
        
        if (rightPanelGrid != null)
        {
            _tasksRow = rightPanelGrid.RowDefinitions[0];  // Row index 0 (задания)
            _eventsRow = rightPanelGrid.RowDefinitions[2]; // Row index 2 (события)
        }

        _dbService = new PostgresDBService();
        await LoadUISettingsAsync();
    }

    private async Task LoadUISettingsAsync()
    {
        if (_dbService == null) return;

        try
        {
            var settings = await _dbService.LoadUISettingsAsync();

            if (_mnemoRow != null && settings.TryGetValue("MnemoRowHeight", out var mnemoHeight) && mnemoHeight > 0)
                _mnemoRow.Height = new GridLength(mnemoHeight, GridUnitType.Star);

            if (_bottomRow != null && settings.TryGetValue("BottomRowHeight", out var bottomHeight) && bottomHeight > 0)
                _bottomRow.Height = new GridLength(bottomHeight, GridUnitType.Star);

            if (_leftColumn != null && settings.TryGetValue("LeftColumnWidth", out var leftWidth) && leftWidth > 0)
                _leftColumn.Width = new GridLength(leftWidth, GridUnitType.Star);

            if (_rightColumn != null && settings.TryGetValue("RightColumnWidth", out var rightWidth) && rightWidth > 0)
                _rightColumn.Width = new GridLength(rightWidth, GridUnitType.Star);

            if (_tasksRow != null && settings.TryGetValue("TasksRowHeight", out var tasksHeight) && tasksHeight > 0)
                _tasksRow.Height = new GridLength(tasksHeight, GridUnitType.Star);

            if (_eventsRow != null && settings.TryGetValue("EventsRowHeight", out var eventsHeight) && eventsHeight > 0)
                _eventsRow.Height = new GridLength(eventsHeight, GridUnitType.Star);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка загрузки UI настроек: {ex.Message}");
        }
    }

    private async void GridSplitter_DragCompleted(object? sender, VectorEventArgs e)
    {
        if (_dbService == null) return;

        try
        {
            if (_mnemoRow != null)
                await _dbService.SaveUISettingAsync("MnemoRowHeight", _mnemoRow.Height.Value);
            if (_bottomRow != null)
                await _dbService.SaveUISettingAsync("BottomRowHeight", _bottomRow.Height.Value);
            if (_leftColumn != null)
                await _dbService.SaveUISettingAsync("LeftColumnWidth", _leftColumn.Width.Value);
            if (_rightColumn != null)
                await _dbService.SaveUISettingAsync("RightColumnWidth", _rightColumn.Width.Value);
            if (_tasksRow != null)
                await _dbService.SaveUISettingAsync("TasksRowHeight", _tasksRow.Height.Value);
            if (_eventsRow != null)
                await _dbService.SaveUISettingAsync("EventsRowHeight", _eventsRow.Height.Value);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка сохранения UI настроек: {ex.Message}");
        }
    }

    private void RevealSection(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem &&
            menuItem.Parent is MenuItem &&
            (menuItem.Parent as MenuItem)?.Parent is ContextMenu contextMenu &&
            contextMenu.PlacementTarget is Button button)
        {
            button.Opacity = 1;
            var tag = button.Tag?.ToString();
            if (!string.IsNullOrEmpty(tag))
            {
                var names = tag.Split(',', StringSplitOptions.RemoveEmptyEntries);
                foreach (var name in names)
                {
                    var tb = this.FindControl<TextBox>(name.Trim());
                    if (tb != null)
                    {
                        tb.Opacity = 1;
                        tb.IsHitTestVisible = true;
                    }
                }
            }
        }
    }

    private void ReportMenuItem_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: ARMReport report })
        {
            var command = report.OpenCommand;
            if (command?.CanExecute(null) == true)
            {
                command.Execute(null);
            }
        }
    }

}