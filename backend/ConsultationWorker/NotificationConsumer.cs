using System.Text;
using System.Text.Json;
using Application.Common;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ConsultationWorker;

public class NotificationConsumer : BackgroundService
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationConsumer> _logger;

    private readonly Dictionary<string, string> _queueMap = new()
    {
        { "appointment.booked.queue", "appointment.booked" },
        { "appointment.confirmed.queue", "appointment.confirmed" },
        { "appointment.cancelled.queue", "appointment.cancelled" },
        { "consultation.completed.queue", "consultation.completed" }
    };

public NotificationConsumer(IConnection connection, IServiceScopeFactory scopeFactory, ILogger<NotificationConsumer> logger)
{
    _connection = connection;
    _channel = connection.CreateModel();
    _scopeFactory = scopeFactory;
    _logger = logger;

    // Declare exchange
    _channel.ExchangeDeclare("appointment.exchange", ExchangeType.Direct, durable: true);

    // Declare queues with DLQ and bind them
    var queues = new[]
    {
        ("appointment.booked.queue",    "appointment.booked"),
        ("appointment.confirmed.queue", "appointment.confirmed"),
        ("appointment.cancelled.queue", "appointment.cancelled"),
        ("consultation.completed.queue","consultation.completed"),
    };

    foreach (var (queue, routingKey) in queues)
    {
        var dlqName = queue + ".dlq";

        // Declare DLQ first
        _channel.QueueDeclare(dlqName, durable: true, exclusive: false, autoDelete: false);

        // Declare main queue with dead-letter routing
        var args = new Dictionary<string, object>
        {
            { "x-dead-letter-exchange", "" },
            { "x-dead-letter-routing-key", dlqName }
        };
        _channel.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false, arguments: args);
        _channel.QueueBind(queue, "appointment.exchange", routingKey);
    }
}

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        foreach (var (queue, routingKey) in _queueMap)
        {
            var consumer = new EventingBasicConsumer(_channel);
            consumer.Received += async (_, ea) =>
            {
                var body = Encoding.UTF8.GetString(ea.Body.ToArray());
                try
                {
                    await HandleMessageAsync(routingKey, body);
                    _channel.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process message from {Queue}", queue);
                    _channel.BasicNack(ea.DeliveryTag, false, requeue: false); // goes to DLQ
                }
            };
            _channel.BasicConsume(queue, autoAck: false, consumer);
        }
        return Task.CompletedTask;
    }

    private async Task HandleMessageAsync(string routingKey, string body)
    {
        using var scope = _scopeFactory.CreateScope();
        var notificationRepo = scope.ServiceProvider.GetRequiredService<INotificationRepository>();

        switch (routingKey)
        {
            case "appointment.booked":
            {
                var e = JsonSerializer.Deserialize<AppointmentBookedEvent>(body)!;
                await notificationRepo.CreateAsync(new Notification
                {
                    UserId = e.DoctorUserId,
                    Title = "New Appointment Request",
                    Message = $"New appointment request from {e.PatientName} on {e.SlotDate} at {e.SlotTime}.",
                    Type = "AppointmentBooked"
                });
                _logger.LogInformation("Notification created for doctor {DoctorId}", e.DoctorUserId);
                break;
            }
            case "appointment.confirmed":
            {
                var e = JsonSerializer.Deserialize<AppointmentConfirmedEvent>(body)!;
                await notificationRepo.CreateAsync(new Notification
                {
                    UserId = e.PatientId,
                    Title = "Appointment Confirmed",
                    Message = $"Your appointment with {e.DoctorName} has been confirmed.",
                    Type = "AppointmentConfirmed"
                });
                break;
            }
            case "appointment.cancelled":
            {
                var e = JsonSerializer.Deserialize<AppointmentCancelledEvent>(body)!;
                await notificationRepo.CreateAsync(new Notification
                {
                    UserId = e.PatientId,
                    Title = "Appointment Cancelled",
                    Message = $"Your appointment has been cancelled by {e.CancelledBy}.",
                    Type = "AppointmentCancelled"
                });
                await notificationRepo.CreateAsync(new Notification
                {
                    UserId = e.DoctorUserId,
                    Title = "Appointment Cancelled",
                    Message = $"An appointment has been cancelled by {e.CancelledBy}.",
                    Type = "AppointmentCancelled"
                });
                break;
            }
            case "consultation.completed":
            {
                var e = JsonSerializer.Deserialize<ConsultationCompletedEvent>(body)!;
                await notificationRepo.CreateAsync(new Notification
                {
                    UserId = e.PatientId,
                    Title = "Consultation Completed",
                    Message = "Your consultation is complete. Please leave a review for your doctor.",
                    Type = "ConsultationCompleted"
                });
                break;
            }
        }
    }

    public override void Dispose()
    {
        _channel?.Close();
        base.Dispose();
    }
}