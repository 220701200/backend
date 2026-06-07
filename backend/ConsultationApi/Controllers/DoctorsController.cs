using System.Security.Claims;
using Application.Common;
using Application.DTOs.Doctors;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConsultationApi.Controllers;

[ApiController]
[Route("api/doctors")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorService _doctorService;
    public DoctorsController(IDoctorService doctorService) => _doctorService = doctorService;

    [HttpGet]
    public async Task<IActionResult> GetDoctors([FromQuery] string? specialization, [FromQuery] DateOnly? date)
    {
        var result = await _doctorService.GetDoctorsAsync(specialization, date);
        return Ok(ApiResponse<IEnumerable<DoctorProfileDto>>.Ok(result));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetDoctor(Guid id)
    {
        var result = await _doctorService.GetDoctorByIdAsync(id);
        if (result == null) return NotFound(ApiResponse<object>.Fail("Doctor not found."));
        return Ok(ApiResponse<DoctorProfileDto>.Ok(result));
    }

    [HttpPut("profile")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateDoctorProfileRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _doctorService.UpdateProfileAsync(userId, request);
        return Ok(ApiResponse<DoctorProfileDto>.Ok(result));
    }

    [HttpPost("slots")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> CreateSlot([FromBody] CreateSlotRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _doctorService.CreateSlotAsync(userId, request);
        return Ok(ApiResponse<SlotDto>.Ok(result));
    }

    [HttpDelete("slots/{slotId}")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> DeleteSlot(Guid slotId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _doctorService.DeleteSlotAsync(userId, slotId);
        return Ok(ApiResponse<object>.Ok(null!, "Slot deleted."));
    }

    [HttpPatch("availability")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> ToggleAvailability([FromBody] ToggleAvailabilityRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _doctorService.ToggleAvailabilityAsync(userId, request.IsAvailable);
        return Ok(ApiResponse<object>.Ok(null!, "Availability updated."));
    }

    [HttpGet("{id}/reviews")]
    public async Task<IActionResult> GetReviews(Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = 10,
        [FromServices] IReviewService reviewService = null!)
    {
        var result = await reviewService.GetDoctorReviewsAsync(id, page, pageSize);
        return Ok(ApiResponse<object>.Ok(result));
    }
}