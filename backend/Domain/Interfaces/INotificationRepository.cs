using Domain.Entities;

namespace Domain.Interfaces;

public interface INotificationRepository
{
    Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId);
    Task<Notification?> GetByIdAsync(Guid id);
    Task<Notification> CreateAsync(Notification notification);
    Task MarkReadAsync(Guid id);
    Task MarkAllReadAsync(Guid userId);
}