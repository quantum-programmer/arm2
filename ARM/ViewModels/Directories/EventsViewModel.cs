using ARM.Models;
using ARM.Services;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using ConsoleDB.Repository;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ARM.ViewModels.Directories
{
    public class EventsViewModel : ObservableObject, IDisposable
    {
        private readonly EventRepository _repository;
        private readonly PostgresDBService _dbService;
        private readonly DbNotificationService _notifications;
        private CancellationTokenSource _cts = new();
        private bool _disposed = false;

        public EventsViewModel(PostgresDBService dbService, DbNotificationService notifications)
        {
            _dbService = dbService;
            _notifications = notifications;
            _repository = new EventRepository(_dbService);

            Task.Run(LoadEventsAsync);

            _notifications.Subscribe("events_created", async payload =>
            {
                if (int.TryParse(payload, out int eventId))
                {
                    try
                    {
                        var eventItem = await _repository.GetEventByIdAsync(eventId);
                        if (eventItem != null)
                        {
                            AddEvent(eventItem);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error processing event notification");
                    }
                }
            });
        }

        public ObservableCollection<EventModel> Events { get; } = new();

        public async Task LoadEventsAsync()
        {
            try
            {
                var events = await _repository.GetEventsAsync();

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    Events.Clear();
                    foreach (var eventItem in events)
                    {
                        Events.Add(eventItem);
                    }
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error loading events");
            }
        }

        private void AddEvent(EventModel eventItem)
        {
            Log.Information("AddEvent called for {Event}", eventItem.Event);

            Dispatcher.UIThread.Post(() =>
            {
                Log.Information("UI thread inserting event {Event}", eventItem.Event);
                Events.Insert(0, eventItem);
            });
        }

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
