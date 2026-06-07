using System.Security.Claims;
using Application.Common;
using Application.DTOs.Chat;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultationApi.Controllers;

[ApiController]
[Route("api/sessions")]
[Authorize]
public class SessionsController : ControllerBase
{
    private readonly IChatService _chatService;
    public SessionsController(IChatService chatService) => _chatService = chatService;

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("{sessionId}/messages")]
    public async Task<IActionResult> GetMessages(Guid sessionId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var messages = await _chatService.GetMessagesAsync(sessionId, page, pageSize);
        return Ok(ApiResponse<IEnumerable<ChatMessageDto>>.Ok(messages));
    }

    [HttpPost("{sessionId}/messages")]
    public async Task<IActionResult> SendMessage(Guid sessionId, [FromBody] SendMessageRequest request)
    {
        var msg = await _chatService.SendMessageAsync(sessionId, UserId, request.Message);
        return Ok(ApiResponse<ChatMessageDto>.Ok(msg));
    }

    [HttpPatch("{sessionId}/messages/read")]
    public async Task<IActionResult> MarkRead(Guid sessionId)
    {
        await _chatService.MarkReadAsync(sessionId, UserId);
        return Ok(ApiResponse<object>.Ok(null!, "Messages marked as read."));
    }
}