using Domain.Entities;

namespace Domain.Interfaces;

public interface ISessionRepository
{
    Task<ConsultationSession?> GetByIdAsync(Guid id);
    Task<ConsultationSession?> GetByAppointmentIdAsync(Guid appointmentId);
    Task<ConsultationSession> CreateAsync(ConsultationSession session);
    Task<ConsultationSession> UpdateAsync(ConsultationSession session);
    Task<IEnumerable<ChatMessage>> GetMessagesAsync(Guid sessionId, int page, int pageSize);
    Task<ChatMessage> AddMessageAsync(ChatMessage message);
    Task MarkMessagesReadAsync(Guid sessionId, Guid userId);
}