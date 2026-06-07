using System.Security.Claims;
using Application.Common;
using Application.DTOs.Appointments;
using Application.DTOs.Reviews;
using Application.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultationApi.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _service;
    private readonly IReviewService _reviewService;

    public AppointmentsController(IAppointmentService service, IReviewService reviewService)
    {
        _service = service;
        _reviewService = reviewService;
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string Role => User.FindFirstValue(ClaimTypes.Role)!;

    [HttpPost]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> Book([FromBody] BookAppointmentRequest request)
    {
        var result = await _service.BookAsync(UserId, request);
        return Ok(ApiResponse<AppointmentDto>.Ok(result, "Appointment booked."));
    }

    [HttpGet]
    public async Task<IActionResult> GetMyAppointments(
        [FromQuery] AppointmentStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _service.GetMyAppointmentsAsync(UserId, Role, status, page, pageSize);
        return Ok(ApiResponse<IEnumerable<AppointmentDto>>.Ok(result));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id, UserId);
        if (result == null) return NotFound(ApiResponse<object>.Fail("Not found."));
        return Ok(ApiResponse<AppointmentDto>.Ok(result));
    }

    [HttpPatch("{id}/confirm")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> Confirm(Guid id)
    {
        var result = await _service.ConfirmAsync(id, UserId);
        return Ok(ApiResponse<AppointmentDto>.Ok(result));
    }

    [HttpPatch("{id}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var result = await _service.CancelAsync(id, UserId, Role);
        return Ok(ApiResponse<AppointmentDto>.Ok(result));
    }

    [HttpPost("{id}/session/start")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> StartSession(Guid id)
    {
        var result = await _service.StartSessionAsync(id, UserId);
        return Ok(ApiResponse<AppointmentDto>.Ok(result, "Session started."));
    }

    [HttpPost("{id}/session/end")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> EndSession(Guid id)
    {
        var result = await _service.EndSessionAsync(id, UserId);
        return Ok(ApiResponse<AppointmentDto>.Ok(result, "Session ended."));
    }

    [HttpPost("{id}/review")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> CreateReview(Guid id, [FromBody] CreateReviewRequest request)
    {
        var result = await _reviewService.CreateReviewAsync(id, UserId, request);
        return Ok(ApiResponse<object>.Ok(result, "Review submitted."));
    }
}