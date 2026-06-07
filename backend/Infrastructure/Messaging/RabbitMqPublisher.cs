using System.Text;
using System.Text.Json;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Infrastructure.Messaging;

public class RabbitMqPublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(IConnection connection, ILogger<RabbitMqPublisher> logger)
    {
        _connection = connection;
        _channel = connection.CreateModel();
        _logger = logger;

        // Declare exchange
        _channel.ExchangeDeclare("appointment.exchange", ExchangeType.Direct, durable: true);

        // Declare queues and bind
        var queues = new[]
        {
            ("appointment.booked.queue", "appointment.booked"),
            ("appointment.confirmed.queue", "appointment.confirmed"),
            ("appointment.cancelled.queue", "appointment.cancelled"),
            ("consultation.completed.queue", "consultation.completed"),
        };

        foreach (var (queue, routingKey) in queues)
        {
            var dlqName = queue + ".dlq";
            // DLQ
            _channel.QueueDeclare(dlqName, durable: true, exclusive: false, autoDelete: false);
            // Main queue with DLQ
            var args = new Dictionary<string, object>
            {
                { "x-dead-letter-exchange", "" },
                { "x-dead-letter-routing-key", dlqName }
            };
            _channel.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false, arguments: args);
            _channel.QueueBind(queue, "appointment.exchange", routingKey);
        }
    }

    public Task PublishAsync<T>(string exchange, string routingKey, T message)
    {
        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);
        var props = _channel.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = "application/json";
        _channel.BasicPublish(exchange, routingKey, props, body);
        _logger.LogInformation("Published {RoutingKey} to {Exchange}", routingKey, exchange);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
    }
}