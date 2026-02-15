using ChatLLM.Maui.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace ChatLLM.Maui.Services;

public class RabbitMQService : IRabbitMQService
{
    private IConnection? _connection;
    private IModel? _channel;
    private RabbitMQConfiguration? _config;

    public bool IsConnected => _connection?.IsOpen ?? false;
    public event EventHandler<string>? MessageReceived;

    public Task<bool> ConnectAsync(RabbitMQConfiguration config)
    {
        try
        {
            _config = config;
            
            var factory = new ConnectionFactory
            {
                HostName = config.Host,
                Port = config.Port,
                UserName = config.Username,
                Password = config.Password
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            // Declarar el exchange
            _channel.ExchangeDeclare(
                exchange: config.ExchangeName,
                type: config.ExchangeType,
                durable: false,
                autoDelete: false,
                arguments: null);

            // Declarar la cola propia
            _channel.QueueDeclare(
                queue: config.MyQueue,
                durable: false,
                exclusive: false,
                autoDelete: true,
                arguments: null);

            // Bind la cola al exchange
            _channel.QueueBind(
                queue: config.MyQueue,
                exchange: config.ExchangeName,
                routingKey: config.RoutingKey);

            System.Diagnostics.Debug.WriteLine($"RabbitMQ conectado: Exchange={config.ExchangeName}, Queue={config.MyQueue}");
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error conectando a RabbitMQ: {ex.Message}");
            return Task.FromResult(false);
        }
    }

    public Task StartListeningAsync(string queue)
    {
        if (_channel == null)
            return Task.CompletedTask;

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += (sender, e) =>
        {
            var body = e.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            System.Diagnostics.Debug.WriteLine($"Mensaje recibido en {queue}: {message.Substring(0, Math.Min(50, message.Length))}...");
            MessageReceived?.Invoke(this, message);
        };

        _channel.BasicConsume(
            queue: queue,
            autoAck: true,
            consumer: consumer);

        System.Diagnostics.Debug.WriteLine($"Escuchando en cola: {queue}");
        return Task.CompletedTask;
    }

    public Task SendMessageAsync(string message, string queue)
    {
        // Este método ahora publica en el exchange, no directamente a la cola
        if (_channel == null || _config == null)
            return Task.CompletedTask;

        try
        {
            var body = Encoding.UTF8.GetBytes(message);
            _channel.BasicPublish(
                exchange: _config.ExchangeName,
                routingKey: _config.RoutingKey,
                basicProperties: null,
                body: body);

            System.Diagnostics.Debug.WriteLine($"Mensaje publicado en exchange {_config.ExchangeName}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error enviando mensaje: {ex.Message}");
        }

        return Task.CompletedTask;
    }

    public Task PurgeQueueAsync(string queue)
    {
        if (_channel == null)
            return Task.CompletedTask;

        try
        {
            _channel.QueuePurge(queue);
            System.Diagnostics.Debug.WriteLine($"Cola {queue} purgada/limpiada.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error purgando cola: {ex.Message}");
        }

        return Task.CompletedTask;
    }

    public Task DisconnectAsync()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
        System.Diagnostics.Debug.WriteLine("RabbitMQ desconectado");
        return Task.CompletedTask;
    }
}
