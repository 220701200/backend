using System.Security.Claims;
using Application.Services;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ConsultationApi.Hubs;

[Authorize]
public class ConsultationHub : Hub
{
    private readonly IChatService _chatService;
    private readonly ICacheService _cache;

    public ConsultationHub(IChatService chatService, ICacheService cache)
    {
        _chatService = chatService;
        _cache = cache;
    }

    private Guid UserId => Guid.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string UserName => Context.User!.FindFirstValue(ClaimTypes.Name) ?? "Unknown";

    public async Task JoinSession(string sessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
        // Store connection ID in Redis
        await _cache.SetAsync(
            $"session:active:{sessionId}:{UserId}",
            Context.ConnectionId,
            TimeSpan.FromMinutes(30));
        await Clients.Group(sessionId).SendAsync("UserJoined", new { userId = UserId, name = UserName });
    }

    public async Task LeaveSession(string sessionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
        await _cache.RemoveAsync($"session:active:{sessionId}:{UserId}");
    }

    public async Task SendMessage(string sessionId, string text)
    {
        var msg = await _chatService.SendMessageAsync(Guid.Parse(sessionId), UserId, text);
        await Clients.Group(sessionId).SendAsync("ReceiveMessage", new
        {
            senderId = msg.SenderId,
            senderName = msg.SenderName,
            text = msg.Message,
            sentAt = msg.SentAt
        });
    }

    public async Task MarkRead(string sessionId)
        => await _chatService.MarkReadAsync(Guid.Parse(sessionId), UserId);

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}