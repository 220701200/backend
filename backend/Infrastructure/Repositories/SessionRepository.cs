using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class SessionRepository : ISessionRepository
{
    private readonly AppDbContext _db;
    public SessionRepository(AppDbContext db) => _db = db;

    public async Task<ConsultationSession?> GetByIdAsync(Guid id)
        => await _db.ConsultationSessions.Include(s => s.ChatMessages).FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ConsultationSession?> GetByAppointmentIdAsync(Guid appointmentId)
        => await _db.ConsultationSessions.FirstOrDefaultAsync(s => s.AppointmentId == appointmentId);

    public async Task<ConsultationSession> CreateAsync(ConsultationSession session)
    {
        _db.ConsultationSessions.Add(session);
        await _db.SaveChangesAsync();
        return session;
    }

    public async Task<ConsultationSession> UpdateAsync(ConsultationSession session)
    {
        _db.ConsultationSessions.Update(session);
        await _db.SaveChangesAsync();
        return session;
    }

    public async Task<IEnumerable<ChatMessage>> GetMessagesAsync(Guid sessionId, int page, int pageSize)
        => await _db.ChatMessages
            .Include(m => m.Sender)
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.SentAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

    public async Task<ChatMessage> AddMessageAsync(ChatMessage message)
    {
        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync();
        return message;
    }

    public async Task MarkMessagesReadAsync(Guid sessionId, Guid userId)
    {
        var msgs = await _db.ChatMessages
            .Where(m => m.SessionId == sessionId && m.SenderId != userId && !m.IsRead)
            .ToListAsync();
        msgs.ForEach(m => m.IsRead = true);
        await _db.SaveChangesAsync();
    }
}