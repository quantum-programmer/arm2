using System;
using Avalonia;
using Serilog;
using System.IO;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ARM.Services;
using ARM.ViewModels;

namespace ARM
{
    internal sealed class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .WriteTo.File(Path.Combine(AppContext.BaseDirectory, "app.log"), rollingInterval: RollingInterval.Day)
                .CreateLogger();

            var host = Host.CreateDefaultBuilder(args)
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton<PostgresDBService>();
                    services.AddSingleton<DbNotificationService>();
                    services.AddSingleton<OpcConfig>(provider => new OpcConfig
                    {
                        ServerUrl = "opc.tcp://localhost:4840", // Change this to your OPC server URL
                        Username = "", // Add credentials if needed
                        Password = "", // Add credentials if needed
                        UseSecurity = false, // Set to true if security is required
                        Enabled = true
                    });
                    services.AddSingleton<IOpcService, OpcService>();
                    services.AddSingleton<MainViewModel>();
                    services.AddSingleton<MainWindowViewModel>();
                    services.AddSingleton(Log.Logger);
                })
                .Build();

            try
            {
                BuildAvaloniaApp(host.Services)
                    .StartWithClassicDesktopLifetime(args);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application terminated unexpectedly");
            }
            finally
            {
                Log.CloseAndFlush();
                host.Dispose();
            }
        }

        public static AppBuilder BuildAvaloniaApp(IServiceProvider serviceProvider)
        {
            return AppBuilder.Configure<App>(() => new App(serviceProvider))
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace();
        }
    }
}