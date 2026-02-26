using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia;
using System.Threading.Tasks;
using Avalonia.Controls;
using System.Linq;
using Avalonia;

public interface IDialogService
{
    Task ShowErrorAsync(string message);
    Task ShowInfoAsync(string message);
    Task<bool> ShowConfirmationAsync(string message);
}

public class DialogService : IDialogService
{
    private Window? GetOwner()
    {
        if (Application.Current?.ApplicationLifetime
            is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.Windows.FirstOrDefault(w => w.IsActive)
                   ?? desktop.MainWindow;
        }

        return null;
    }

    public Task ShowErrorAsync(string message)
        => ShowMessageAsync("Ошибка", message, Icon.Error);

    public Task ShowInfoAsync(string message)
        => ShowMessageAsync("Информация", message, Icon.Info);

    public async Task<bool> ShowConfirmationAsync(string message)
    {
        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            var owner = GetOwner();

            var box = MessageBoxManager.GetMessageBoxStandard(
                "Подтверждение",
                message,
                ButtonEnum.YesNo,
                Icon.Question);

            var result = owner != null
                ? await box.ShowWindowDialogAsync(owner)
                : await box.ShowAsync();

            return result == ButtonResult.Yes;
        });
    }

    private async Task ShowMessageAsync(string title, string message, Icon icon)
    {
        await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            var owner = GetOwner();

            var box = MessageBoxManager.GetMessageBoxStandard(
                title,
                message,
                ButtonEnum.Ok,
                icon);

            if (owner != null)
                await box.ShowWindowDialogAsync(owner);
            else
                await box.ShowAsync();
        });
    }
}