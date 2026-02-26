using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ARM.Services;
using Npgsql;

public class DbNotificationService : IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly Dictionary<string, List<Func<string, Task>>> _handlers = new();
    private NpgsqlConnection? _connection;
    private CancellationTokenSource? _cts;
    private bool _disposed;

    public DbNotificationService(PostgresDBService postgresDBService)
    {
        _dataSource = postgresDBService.GetDataSource();
    }
    //public NpgsqlDataSource GetDataSource() => _dataSource;
    /// <summary>
    /// Подписка на канал PostgreSQL LISTEN. Поддерживает несколько обработчиков.
    /// </summary>
    public void Subscribe(string channel, Func<string, Task> handler)
    {
        if (!_handlers.TryGetValue(channel, out var list))
        {
            list = new List<Func<string, Task>>();
            _handlers[channel] = list;
        }

        list.Add(handler);
    }

    /// <summary>
    /// Подписка с автоматической JSON-десериализацией payload.
    /// </summary>
    public void SubscribeJson<T>(string channel, Func<T, Task> handler)
    {
        Subscribe(channel, async payload =>
        {
            try
            {
                var data = JsonSerializer.Deserialize<T>(payload);
                if (data != null)
                    await handler(data);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка JSON-десериализации ({channel}): {ex}");
            }
        });
    }

    public async Task StartAsync()
    {
        _cts = new CancellationTokenSource();
        _ = Task.Run(ReconnectLoop);
    }

    private async Task ReconnectLoop()
    {
        while (!_disposed)
        {
            try
            {
                await ConnectAndListenAsync();
                await WaitLoop();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DbNotificationService] Потеряно соединение: {ex.Message}");
            }

            if (_disposed) break;

            Console.WriteLine("[DbNotificationService] Переподключение через 5 секунд...");
            await Task.Delay(5000);
        }
    }

    private async Task ConnectAndListenAsync()
    {
        _connection = await _dataSource.OpenConnectionAsync();

        _connection.Notification += OnNotification;

        foreach (var channel in _handlers.Keys)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText = $"LISTEN {channel};";
            await cmd.ExecuteNonQueryAsync();
        }

        Console.WriteLine("[DbNotificationService] Успешно подключено к PostgreSQL.");
    }

    private async Task WaitLoop()
    {
        while (!_cts!.IsCancellationRequested &&
               _connection!.FullState == System.Data.ConnectionState.Open)
        {
            await _connection.WaitAsync(_cts.Token);
        }
    }

    private async void OnNotification(object sender, NpgsqlNotificationEventArgs e)
    {
        if (_disposed) return;

        if (_handlers.TryGetValue(e.Channel, out var list))
        {
            foreach (var handler in list)
            {
                try
                {
                    await handler(e.Payload);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка обработчика ({e.Channel}): {ex}");
                }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;

        try
        {
            _cts?.Cancel();
            if (_connection != null)
                await _connection.CloseAsync();
        }
        catch { }
    }
}
