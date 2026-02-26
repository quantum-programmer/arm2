using ARM.Models;
using ARM.Services;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using ConsoleDB.Repository;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace ARM.ViewModels.Directories
{
    public class TaskViewModel : ObservableObject, IDisposable
    {
        private readonly TaskRepository _repository;
        //private readonly DbContext _dbContext;
        private readonly PostgresDBService _dbService;
        private readonly DbNotificationService _notifications;
        private CancellationTokenSource _cts = new();
        private bool _disposed = false;

        public TaskViewModel(PostgresDBService dbService, DbNotificationService notifications)
        {
            _dbService = dbService;
            _notifications = notifications;
            _repository = new TaskRepository(_dbService);

            //Автоматическая загрузка при создании
            Task.Run(LoadTasksAsync);

            //Подписка на уведомления
            _notifications.Subscribe("jobsn_created", async payload =>
            {

                if (int.TryParse(payload, out int job64))
                {
                    try
                    {
                        var task = await _repository.GetTaskByIdAsync(job64);
                        if (task != null)
                        {
                            AddTask(task);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error processing task notification");
                    }
                }
                  
            });

        }

        public ObservableCollection<TaskModel> Tasks { get; } = new();

        public async Task LoadTasksAsync()
        {
            try
            {
                var tasks = await _repository.GetTasksAsync();

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    Tasks.Clear();
                    foreach (var task in tasks)
                    {
                        Tasks.Add(task);
                    }
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error loading tasks");
            }
        }
        private void AddTask(TaskModel task)
        {
            Log.Information("AddTask called for {Job64}", task.Job64);

            Dispatcher.UIThread.Post(() =>
            {
                Log.Information("UI thread inserting task {Job64}", task.Job64);
                Tasks.Insert(0, task);
            });
        }

        //public void AddTask(TaskModel task)
        //{
        //    if (_disposed) return;

        //    Dispatcher.UIThread.Post(() => Tasks.Insert(0, task));
        //}


        public void StopListening() => _cts.Cancel();

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                StopListening();
                _cts?.Dispose();
            }
        }
    }
}
