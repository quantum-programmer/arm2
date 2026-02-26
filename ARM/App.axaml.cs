using Microsoft.Extensions.Hosting;
using ARM.Services;
using ARM.ViewModels;
using ARM.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using MsBox.Avalonia;
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace ARM
{
    public partial class App : Application
    {
        private readonly IServiceProvider _serviceProvider;
        private Process? _opcLoggerProcess;

        // AppHost is now managed by Program.cs, so this declaration and its initialization are removed.
        // public static IHost? AppHost { get; private set; }

        public App(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        private static readonly string MetrologyFileName =
#if VERSION_2B
            "denscalc.dll";
#elif VERSION_2C
            "oildenscalc.dll";
#else
            "default.dll";
#endif

        private static readonly string ValidHash =
#if VERSION_2B
            "C27BD1A545D27B2FAE0A9B81E2AB7CD7";
#elif VERSION_2C
            "99E992D40A2E7FEA5B4C7F3BBE815AC9";
#else
            "DEFAULT_HASH";
#endif
        public static IDialogService DialogService { get; private set; }

        private static string GetOpcLoggerPath()
        {
            string fileName;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                fileName = "opc_logger.exe";
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                fileName = "opc_logger";
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                fileName = "opc_logger";
            else
                fileName = "opc_logger";

            string appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appDirectory, fileName);
        }

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {

                // �������� ����� ����������
                bool metrologyOk = Task.Run(CheckMetrologyFile).Result;
                if (!metrologyOk)
                {
                    desktop.Shutdown();
                    return;
                }

                // ������� ���������� Avalonia data validator
                BindingPlugins.DataValidators.RemoveAt(0);

                DialogService = new DialogService();

                var mainWindow = new MainWindow
                {
                    DataContext = _serviceProvider.GetRequiredService<MainWindowViewModel>(),
                };

#if DEBUG || VERSION_2B || VERSION_2C
                DevToolsExtensions.AttachDevTools(mainWindow);
#endif

                desktop.MainWindow = mainWindow;


                // Подписка на завершение приложения
                desktop.Exit += OnApplicationExit;

                mainWindow.Show();

                // Запуск opc_logger если OPC включен
                var opcConfig = _serviceProvider.GetService<OpcConfig>();
                if (opcConfig?.Enabled == true)
                {
                    StartOpcLogger();
                }
            }

            base.OnFrameworkInitializationCompleted();
        }

        private void OnApplicationExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
        {
            StopOpcLogger();
        }

        private void StartOpcLogger()
        {
            try
            {
                var opcLoggerPath = GetOpcLoggerPath();
                if (!File.Exists(opcLoggerPath))
                {
                    Log.Warning("opc_logger не найден по пути: {Path}", opcLoggerPath);
                    return;
                }

                _opcLoggerProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = opcLoggerPath,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                _opcLoggerProcess.Start();
                Log.Information("opc_logger запущен: {Path}", opcLoggerPath);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка при запуске opc_logger");
            }
        }

        private void StopOpcLogger()
        {
            try
            {
                if (_opcLoggerProcess != null && !_opcLoggerProcess.HasExited)
                {
                    _opcLoggerProcess.Kill();
                    _opcLoggerProcess.WaitForExit(3000);
                    Log.Information("opc_logger остановлен");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ошибка при остановке opc_logger");
            }
            finally
            {
                _opcLoggerProcess?.Dispose();
                _opcLoggerProcess = null;
            }
        }

        private async Task<bool> CheckMetrologyFile()
        {
            if (!File.Exists(MetrologyFileName))
            {
                await ShowError("���� ���������� �� ������!");
                return false;
            }

            var fileHash = GetFileHash(MetrologyFileName);
            if (!string.Equals(fileHash, ValidHash, StringComparison.OrdinalIgnoreCase))
            {
                await ShowError("������ �������� ����������: ���� �������� ��� ��������.");
                return false;
            }

            return true;
        }

        private string GetFileHash(string filePath)
        {
            using var md5 = MD5.Create();
            using var stream = File.OpenRead(filePath);
            var hashBytes = md5.ComputeHash(stream);
            return BitConverter.ToString(hashBytes).Replace("-", "");
        }

        private async Task ShowError(string message)
        {
            // ������������ ����� �� UI-������ ������
            await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                var messageBox = MessageBoxManager.GetMessageBoxStandard("������", message);
                await messageBox.ShowAsync();
            });
        }
    }
}
