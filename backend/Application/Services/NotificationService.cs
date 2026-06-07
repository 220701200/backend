using Application.DTOs.Notifications;
using Domain.Interfaces;

namespace Application.Services;

public interface INotificationService
{
    Task<IEnumerable<NotificationDto>> GetMyNotificationsAsync(Guid userId);
    Task MarkReadAsync(Guid id);
    Task MarkAllReadAsync(Guid userId);
}

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _repo;
    public NotificationService(INotificationRepository repo) => _repo = repo;

    public async Task<IEnumerable<NotificationDto>> GetMyNotificationsAsync(Guid userId)
    {
        var list = await _repo.GetByUserIdAsync(userId);
        return list.Select(n => new NotificationDto
        {
            Id = n.Id,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        });
    }

    public async Task MarkReadAsync(Guid id) => await _repo.MarkReadAsync(id);
    public async Task MarkAllReadAsync(Guid userId) => await _repo.MarkAllReadAsync(userId);
}