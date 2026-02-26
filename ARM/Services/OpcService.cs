using System.Threading;
using ARM.Models;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Opc.Ua;
using Opc.Ua.Client;
using Avalonia.Threading;

namespace ARM.Services
{
    public class OpcService : IOpcService, IDisposable
    {
        private readonly ILogger _logger;
        private readonly ConcurrentDictionary<string, OpcTagModel> _registeredTags = new();
        private Session _session;
        private Subscription _subscription;
        private CancellationTokenSource? _cts;
        private Task? _monitoringTask;
        private bool _isConnected = false;
        private string _connectionErrorMessage = string.Empty;
        private readonly OpcConfig _config;

        public bool IsEnabled => _config.Enabled;

        public bool IsConnected
        {
            get => _isConnected;
            private set
            {
                _isConnected = value;
                if (!_isConnected && !string.IsNullOrEmpty(_connectionErrorMessage))
                {
                    // Show error dialog if connection fails
                    Task.Run(async () =>
                    {
                        // Retry mechanism to handle timing issues with DialogService initialization
                        int maxRetries = 10;
                        int retryDelay = 500; // 500ms between retries

                        for (int i = 0; i < maxRetries; i++)
                        {
                            if (App.DialogService != null)
                            {
                                try
                                {
                                    await App.DialogService.ShowErrorAsync(_connectionErrorMessage);
                                    return; // Success, exit the retry loop
                                }
                                catch (Exception ex)
                                {
                                    _logger.Error(ex, "Error showing dialog: {Message}", ex.Message);
                                    break; // Exit on exception
                                }
                            }

                            // Wait before next retry
                            await Task.Delay(retryDelay);
                        }

                        // If we couldn't show the dialog after retries, log the error
                        if (App.DialogService == null)
                        {
                            _logger.Error("Could not show dialog error after {MaxRetries} attempts: {ConnectionErrorMessage}. DialogService is not initialized.", maxRetries, _connectionErrorMessage);
                        }
                    });
                }
            }
        }

        public OpcService(ILogger logger, OpcConfig config = null)
        {
            _logger = logger;
            _config = config ?? new OpcConfig();
        }

        public void RegisterTag(OpcTagModel tagModel)
        {
            if (string.IsNullOrEmpty(tagModel.TagName))
            {
                _logger.Warning("Попытка зарегистрировать OpcTagModel без TagName.");
                return;
            }

            // Add or update the tag in our registry
            var isNewTag = !_registeredTags.ContainsKey(tagModel.TagName);
            _registeredTags.AddOrUpdate(tagModel.TagName, tagModel, (key, existingVal) => tagModel);

            // If the service is already monitoring, add the tag to the active subscription
            if (_subscription != null && _session != null && _session.Connected)
            {
                AddTagToActiveSubscription(tagModel, isNewTag);
            }

            _logger.Information("OPC Tag зарегистрирован: {TagName} with initial value: {Value}", tagModel.TagName, tagModel.Value ?? "NULL");
        }

        private void AddTagToActiveSubscription(OpcTagModel tagModel, bool isNewTag)
        {
            try
            {
                // Создаем NodeId правильно - через конструктор с namespace index
                var nodeId = new NodeId(tagModel.TagName, tagModel.NamespaceIndex);
                _logger.Information("Creating MonitoredItem for NodeId: {NodeId}", nodeId);

                var monitoredItem = new MonitoredItem(_subscription.DefaultItem)
                {
                    StartNodeId = nodeId,
                    AttributeId = Attributes.Value,
                    MonitoringMode = MonitoringMode.Reporting,
                    SamplingInterval = 1000,
                    QueueSize = 1,
                    DiscardOldest = true
                };

                // Add event handler for value changes
                var currentTag = tagModel; // Capture the current tag in a local variable
                monitoredItem.Notification += (monitoredItemInner, eventdata) =>
                {
                    // Handle the notification event
                    if (eventdata != null)
                    {
                        // Process the notification values
                        var dataChange = eventdata.NotificationValue as MonitoredItemNotification;
                        if (dataChange?.Value?.Value != null)
                        {
                            var newValue = dataChange.Value.Value.ToString();
                            var nodeId = monitoredItem.StartNodeId.ToString();

                            _logger.Information("OPC Tag update received: {NodeId} = {NewValue}", nodeId, newValue);

                            if (newValue != null)
                            {
                                // Update the tag value on the UI thread to ensure UI updates work properly
                                var valueToUpdate = newValue; // Capture the value in a local variable
                                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                                {
                                    currentTag.Value = valueToUpdate;
                                    _logger.Information("Updated tag '{TagName}' with value: {ValueToUpdate} on UI thread: {OnUIThread}", currentTag.TagName, valueToUpdate, Avalonia.Threading.Dispatcher.UIThread.CheckAccess());
                                }, Avalonia.Threading.DispatcherPriority.Normal);
                            }
                        }
                    }
                };

                _subscription.AddItem(monitoredItem);

                // Apply changes to activate the new monitored item
                _subscription.ApplyChanges();

                // Проверяем статус MonitoredItem
                _logger.Information("MonitoredItem Status: {Status}, StatusCode: {StatusCode}",
                    monitoredItem.Status?.Id, monitoredItem.Status?.Error?.StatusCode);

                // Читаем начальное значение
                try
                {
                    var readValue = _session.ReadValue(nodeId);
                    if (readValue != null && StatusCode.IsGood(readValue.StatusCode))
                    {
                        var initialValue = readValue.Value?.ToString();
                        _logger.Information("Initial value read for {TagName}: {Value}", tagModel.TagName, initialValue);
                        if (initialValue != null)
                        {
                            Dispatcher.UIThread.Post(() => currentTag.Value = initialValue);
                        }
                    }
                    else
                    {
                        _logger.Warning("Failed to read initial value for {TagName}, StatusCode: {StatusCode}",
                            tagModel.TagName, readValue?.StatusCode);
                    }
                }
                catch (Exception readEx)
                {
                    _logger.Error(readEx, "Error reading initial value for {TagName}", tagModel.TagName);
                }

                _logger.Information("Added monitored item for tag: {TagName} to active subscription. IsNewTag: {IsNewTag}",
                    tagModel.TagName, isNewTag);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error adding tag {TagName} to active subscription", tagModel.TagName);
            }
        }

        public void Start()
        {
            _logger.Information("Запуск OPC Service...");

            try
            {
                ConnectToServer();
                IsConnected = true;
                _logger.Information("OPC Service успешно подключен.");

                // Start monitoring tags
                _cts = new CancellationTokenSource();
                _monitoringTask = Task.Run(() => MonitorTags(_cts.Token));
            }
            catch (Exception ex)
            {
                IsConnected = false;
                _connectionErrorMessage = $"Ошибка подключения к OPC серверу: {ex.Message}";
                _logger.Error(ex, _connectionErrorMessage);

                // Show error dialog immediately if connection fails during startup
                Task.Run(async () =>
                {
                    // Retry mechanism to handle timing issues with DialogService initialization
                    int maxRetries = 10;
                    int retryDelay = 500; // 500ms between retries

                    for (int i = 0; i < maxRetries; i++)
                    {
                        if (App.DialogService != null)
                        {
                            try
                            {
                                await App.DialogService.ShowErrorAsync(_connectionErrorMessage);
                                return; // Success, exit the retry loop
                            }
                            catch (Exception dialogEx)
                            {
                                _logger.Error(dialogEx, "Error showing dialog: {Message}", dialogEx.Message);
                                // Continue with retries
                            }
                        }

                        // Wait before next retry
                        await Task.Delay(retryDelay);
                    }

                    // If we couldn't show the dialog after retries, log the error
                    _logger.Error("Could not show dialog error after {MaxRetries} attempts: {ConnectionErrorMessage}. DialogService is not initialized.", maxRetries, _connectionErrorMessage);
                });
            }
        }

        private void ConnectToServer()
        {
            try
            {
                // Configure OPC UA client
                var applicationConfiguration = new ApplicationConfiguration
                {
                    ApplicationName = "ARM OPC Client",
                    ApplicationType = ApplicationType.Client,
                    SecurityConfiguration = new SecurityConfiguration
                    {
                        ApplicationCertificate = new CertificateIdentifier { StoreType = CertificateStoreType.Directory, StorePath = "appcerts" },
                        TrustedPeerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = "trusted" },
                        TrustedIssuerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = "issuer" },
                        RejectedCertificateStore = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = "rejected" },
                        AutoAcceptUntrustedCertificates = true,
                        RejectSHA1SignedCertificates = false,
                        MinimumCertificateKeySize = 1024
                    },
                    ClientConfiguration = new ClientConfiguration()
                };

                // Initialize the configuration
                applicationConfiguration.Validate(ApplicationType.Client).Wait();

                // Create certificate validator
                var certificateValidator = new CertificateValidator();
                certificateValidator.CertificateValidation += (sender, e) => {
                    e.Accept = true;
                };
                certificateValidator.Update(applicationConfiguration.SecurityConfiguration).Wait();
                applicationConfiguration.CertificateValidator = certificateValidator;

                // Discover available endpoints from the server
                EndpointDescription[] endpoints;
                using (var discoveryClient = DiscoveryClient.Create(new Uri(_config.ServerUrl)))
                {
                    var endpointCollection = discoveryClient.GetEndpoints(null);
                    endpoints = endpointCollection.ToArray();
                }

                // Find a suitable endpoint
                EndpointDescription selectedEndpoint = null;

                if (_config.UseSecurity)
                {
                    // Look for endpoint with security
                    selectedEndpoint = endpoints
                        .Where(e => e.SecurityMode != MessageSecurityMode.None)
                        .OrderByDescending(e => e.SecurityLevel)
                        .FirstOrDefault();
                }

                if (selectedEndpoint == null)
                {
                    // Use endpoint without security
                    selectedEndpoint = endpoints
                        .FirstOrDefault(e => e.SecurityMode == MessageSecurityMode.None);
                }

                if (selectedEndpoint == null)
                {
                    throw new Exception("Не найден подходящий endpoint на сервере");
                }

                _logger.Information("Выбран endpoint: {EndpointUrl}, SecurityMode: {SecurityMode}", selectedEndpoint.EndpointUrl, selectedEndpoint.SecurityMode);

                // Determine supported authentication type
                IUserIdentity userIdentity;

                // Check which token types the endpoint supports
                var supportsAnonymous = selectedEndpoint.UserIdentityTokens
                    .Any(t => t.TokenType == UserTokenType.Anonymous);
                var supportsUserName = selectedEndpoint.UserIdentityTokens
                    .Any(t => t.TokenType == UserTokenType.UserName);

                if (!string.IsNullOrEmpty(_config.Username) &&
                    !string.IsNullOrEmpty(_config.Password) &&
                    supportsUserName)
                {
                    userIdentity = new UserIdentity(_config.Username, _config.Password);
                    _logger.Information("Используется аутентификация Username/Password");
                }
                else if (supportsAnonymous)
                {
                    userIdentity = new UserIdentity(new AnonymousIdentityToken());
                    _logger.Information("Используется анонимная аутентификация");
                }
                else
                {
                    throw new Exception("Сервер не поддерживает доступные типы аутентификации");
                }

                var endpointConfiguration = EndpointConfiguration.Create(applicationConfiguration);

                // Create session with the selected endpoint
                var session = Session.Create(
                    applicationConfiguration,
                    new ConfiguredEndpoint(null, selectedEndpoint, endpointConfiguration),
                    false,
                    "ARM OPC Client",
                    (uint)_config.RequestTimeout,
                    userIdentity,
                    new List<string>()).Result;

                _session = session;

                // Create subscription for monitoring
                _subscription = new Subscription(_session.DefaultSubscription)
                {
                    PublishingInterval = (int)_config.SamplingInterval
                };
                _session.AddSubscription(_subscription);
                _subscription.Create();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error connecting to OPC server: {Message}", ex.Message);
                throw;
            }
        }

        private async Task MonitorTags(CancellationToken token)
        {
            _logger.Information("Начинаем мониторинг OPC тегов. Теги будут добавляться динамически по мере регистрации.");

            // Monitor connection status
            while (!token.IsCancellationRequested)
            {
                // Check if session is still connected
                if (_session?.Connected == false)
                {
                    IsConnected = false;
                    _connectionErrorMessage = "Соединение с OPC сервером потеряно.";

                    // Show error dialog
                    _ = Task.Run(async () =>
                    {
                        // Retry mechanism to handle timing issues with DialogService initialization
                        int maxRetries = 10;
                        int retryDelay = 500; // 500ms between retries

                        for (int i = 0; i < maxRetries; i++)
                        {
                            if (App.DialogService != null)
                            {
                                try
                                {
                                    await App.DialogService.ShowErrorAsync(_connectionErrorMessage);
                                    return; // Success, exit the retry loop
                                }
                                catch (Exception ex)
                                {
                                    _logger.Error(ex, "Error showing dialog: {Message}", ex.Message);
                                    // Continue with retries
                                }
                            }

                            // Wait before next retry
                            await Task.Delay(retryDelay);
                        }

                        // If we couldn't show the dialog after retries, log the error
                        _logger.Error("Could not show dialog error after {MaxRetries} attempts: {ConnectionErrorMessage}. DialogService is not initialized.", maxRetries, _connectionErrorMessage);
                    });

                    break; // Exit the monitoring loop
                }

                await Task.Delay(100, token); // Small delay to prevent busy-waiting
            }
        }


        public void Stop()
        {
            _logger.Information("Остановка OPC Service...");

            // Отменяем мониторинг
            try
            {
                _cts?.Cancel();
                _monitoringTask?.Wait(1000);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Error stopping monitoring task");
            }

            // Закрываем подписку
            try
            {
                if (_subscription != null)
                {
                    if (_subscription.Created)
                    {
                        _subscription.Delete(true);
                    }
                    _subscription = null;
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Error closing OPC subscription");
            }

            // Закрываем сессию
            try
            {
                if (_session != null)
                {
                    if (_session.Connected)
                    {
                        _session.Close();
                    }
                    if (!_session.Disposed)
                    {
                        _session.Dispose();
                    }
                    _session = null;
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Error closing OPC session");
            }

            _logger.Information("OPC Service остановлен.");
        }

        public void UpdateConfig(OpcConfig config)
        {
            if (config != null)
            {
                _config.ServerUrl = config.ServerUrl;
                _config.Username = config.Username;
                _config.Password = config.Password;
                _config.UseSecurity = config.UseSecurity;
                _config.RequestTimeout = config.RequestTimeout;
                _config.SamplingInterval = config.SamplingInterval;
            }
        }

        public async Task<bool> ReconnectAsync()
        {
            try
            {
                // Stop current connection
                Stop();

                // Attempt to reconnect
                ConnectToServer();
                IsConnected = true;
                _logger.Information("OPC Service успешно переподключен.");

                // Restart monitoring tags
                _cts = new CancellationTokenSource();
                _monitoringTask = Task.Run(() => MonitorTags(_cts.Token));

                return true;
            }
            catch (Exception ex)
            {
                IsConnected = false;
                _connectionErrorMessage = $"Ошибка повторного подключения к OPC серверу: {ex.Message}";
                _logger.Error(ex, _connectionErrorMessage);

                // Show error dialog
                int maxRetries = 10;
                int retryDelay = 500; // 500ms between retries

                for (int i = 0; i < maxRetries; i++)
                {
                    if (App.DialogService != null)
                    {
                        try
                        {
                            await App.DialogService.ShowErrorAsync(_connectionErrorMessage);
                            return false; // Connection failed
                        }
                        catch (Exception dialogEx)
                        {
                            _logger.Error(dialogEx, "Error showing dialog: {Message}", dialogEx.Message);
                            // Continue with retries
                        }
                    }

                    // Wait before next retry
                    await Task.Delay(retryDelay);
                }

                // If we couldn't show the dialog after retries, log the error
                _logger.Error("Could not show dialog error after {MaxRetries} attempts: {ConnectionErrorMessage}. DialogService is not initialized.", maxRetries, _connectionErrorMessage);
                return false;
            }
        }

        public void Dispose()
        {
            Stop();
            _cts?.Dispose();
        }
    }
}
