using Application.DTOs.Chat;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public interface IChatService
{
    Task<IEnumerable<ChatMessageDto>> GetMessagesAsync(Guid sessionId, int page, int pageSize);
    Task<ChatMessageDto> SendMessageAsync(Guid sessionId, Guid senderId, string message);
    Task MarkReadAsync(Guid sessionId, Guid userId);
}

public class ChatService : IChatService
{
    private readonly ISessionRepository _sessionRepo;
    private readonly IUserRepository _userRepo;

    public ChatService(ISessionRepository sessionRepo, IUserRepository userRepo)
    {
        _sessionRepo = sessionRepo;
        _userRepo = userRepo;
    }

    public async Task<IEnumerable<ChatMessageDto>> GetMessagesAsync(Guid sessionId, int page, int pageSize)
    {
        var messages = await _sessionRepo.GetMessagesAsync(sessionId, page, pageSize);
        return messages.Select(m => new ChatMessageDto
        {
            Id = m.Id,
            SessionId = m.SessionId,
            SenderId = m.SenderId,
            SenderName = m.Sender?.FullName ?? "",
            Message = m.Message,
            SentAt = m.SentAt,
            IsRead = m.IsRead
        });
    }

    public async Task<ChatMessageDto> SendMessageAsync(Guid sessionId, Guid senderId, string message)
    {
        var chatMsg = new ChatMessage
        {
            SessionId = sessionId,
            SenderId = senderId,
            Message = message
        };
        var saved = await _sessionRepo.AddMessageAsync(chatMsg);
        var sender = await _userRepo.GetByIdAsync(senderId);
        return new ChatMessageDto
        {
            Id = saved.Id,
            SessionId = saved.SessionId,
            SenderId = saved.SenderId,
            SenderName = sender?.FullName ?? "",
            Message = saved.Message,
            SentAt = saved.SentAt,
            IsRead = saved.IsRead
        };
    }

    public async Task MarkReadAsync(Guid sessionId, Guid userId)
        => await _sessionRepo.MarkMessagesReadAsync(sessionId, userId);
}