// <company="AVEVA Software, LLC">
// Copyright AVEVA Group Limited and its subsidiaries. All rights reserved.
// </copyright>
// ***********************************************************************
// THIS CODE AND INFORMATION ARE PROVIDED "AS IS" WITHOUT WARRANTY OF ANY
// KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
// IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
// PARTICULAR PURPOSE.
// ***********************************************************************
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OPCUABrowser
{
    public class MqttConnectionConfig
    {
        public string BrokerHost { get; set; } = string.Empty;
        public int BrokerPort { get; set; } = 1883;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public int ConnectionTimeoutSeconds { get; set; } = 30;
        public int KeepAliveSeconds { get; set; } = 60;
        public bool CleanSession { get; set; } = true;
    }

    public interface IMqttConnectionService
    {
        Task<bool> ConnectAsync(CancellationToken cancellationToken = default);
        Task DisconnectAsync(CancellationToken cancellationToken = default);
        bool IsConnected { get; }
        event EventHandler<MqttClientConnectedEventArgs> Connected;
        event EventHandler<MqttClientDisconnectedEventArgs> Disconnected;
    }

    public class MqttConnectionService : IMqttConnectionService, IDisposable
    {
        private readonly ILogger<MqttConnectionService> _logger;
        private readonly MqttConnectionConfig _config;
        private readonly IMqttClient _mqttClient;
        private bool _disposed;

        public bool IsConnected => _mqttClient?.IsConnected ?? false;

        public event EventHandler<MqttClientConnectedEventArgs> Connected;
        public event EventHandler<MqttClientDisconnectedEventArgs> Disconnected;

        public MqttConnectionService(
            IOptions<MqttConnectionConfig> config,
            ILogger<MqttConnectionService> logger)
        {
            _config = config.Value ?? throw new ArgumentNullException(nameof(config));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            ValidateConfiguration();

            var factory = new MqttFactory();
            _mqttClient = factory.CreateMqttClient();

            // Subscribe to connection events
            _mqttClient.ConnectedAsync += OnConnectedAsync;
            _mqttClient.DisconnectedAsync += OnDisconnectedAsync;
        }

        public async Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(MqttConnectionService));

            if (IsConnected)
            {
                _logger.LogInformation("MQTT client is already connected");
                return true;
            }

            try
            {
                _logger.LogInformation("Attempting to connect to MQTT broker at {BrokerHost}:{BrokerPort}",
                    _config.BrokerHost, _config.BrokerPort);

                var options = BuildConnectionOptions();
                var result = await _mqttClient.ConnectAsync(options, cancellationToken);

                if (result.ResultCode == MqttClientConnectResultCode.Success)
                {
                    _logger.LogInformation("Successfully connected to MQTT broker");
                    return true;
                }
                else
                {
                    _logger.LogError("Failed to connect to MQTT broker. Result: {ResultCode}, Reason: {ReasonString}",
                        result.ResultCode, result.ReasonString);
                    return false;
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("MQTT connection attempt was cancelled");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while connecting to MQTT broker");
                return false;
            }
        }

        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(MqttConnectionService));

            if (!IsConnected)
            {
                _logger.LogInformation("MQTT client is already disconnected");
                return;
            }

            try
            {
                _logger.LogInformation("Disconnecting from MQTT broker");

                var disconnectOptions = new MqttClientDisconnectOptionsBuilder()
                    .WithReason(MqttClientDisconnectOptionsReason.NormalDisconnection)
                    .Build();

                await _mqttClient.DisconnectAsync(disconnectOptions, cancellationToken);
                _logger.LogInformation("Successfully disconnected from MQTT broker");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while disconnecting from MQTT broker");
                throw;
            }
        }

        private MqttClientOptions BuildConnectionOptions()
        {
            var clientId = !string.IsNullOrEmpty(_config.ClientId)
                ? _config.ClientId
                : $"client_{Environment.MachineName}_{Guid.NewGuid():N}";

            return new MqttClientOptionsBuilder()
                .WithTcpServer(_config.BrokerHost, _config.BrokerPort)
                .WithCredentials(_config.Username, _config.Password)
                .WithClientId(clientId)
                .WithCleanSession(_config.CleanSession)
                .WithTimeout(TimeSpan.FromSeconds(_config.ConnectionTimeoutSeconds))
                .WithKeepAlivePeriod(TimeSpan.FromSeconds(_config.KeepAliveSeconds))
                .WithWillQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();
        }

        private void ValidateConfiguration()
        {
            if (string.IsNullOrWhiteSpace(_config.BrokerHost))
                throw new ArgumentException("MQTT broker host cannot be null or empty", nameof(_config.BrokerHost));

            if (_config.BrokerPort <= 0 || _config.BrokerPort > 65535)
                throw new ArgumentException("MQTT broker port must be between 1 and 65535", nameof(_config.BrokerPort));

            if (_config.ConnectionTimeoutSeconds <= 0)
                throw new ArgumentException("Connection timeout must be greater than 0", nameof(_config.ConnectionTimeoutSeconds));

            if (_config.KeepAliveSeconds <= 0)
                throw new ArgumentException("Keep alive interval must be greater than 0", nameof(_config.KeepAliveSeconds));
        }

        private Task OnConnectedAsync(MqttClientConnectedEventArgs e)
        {
            _logger.LogInformation("MQTT client connected successfully");
            Connected?.Invoke(this, e);
            return Task.CompletedTask;
        }

        private Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs e)
        {
            _logger.LogWarning("MQTT client disconnected. Reason: {Reason}", e.Reason);
            Disconnected?.Invoke(this, e);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                if (IsConnected)
                {
                    _mqttClient?.DisconnectAsync().GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during disposal");
            }
            finally
            {
                _mqttClient?.Dispose();
                _disposed = true;
            }
        }
    }
}

