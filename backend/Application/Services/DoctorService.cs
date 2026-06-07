using Application.DTOs.Doctors;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public interface IDoctorService
{
    Task<IEnumerable<DoctorProfileDto>> GetDoctorsAsync(string? specialization, DateOnly? date);
    Task<DoctorProfileDto?> GetDoctorByIdAsync(Guid id);
    Task<DoctorProfileDto> UpdateProfileAsync(Guid userId, UpdateDoctorProfileRequest request);
    Task<SlotDto> CreateSlotAsync(Guid userId, CreateSlotRequest request);
    Task DeleteSlotAsync(Guid userId, Guid slotId);
    Task ToggleAvailabilityAsync(Guid userId, bool isAvailable);
}

public class DoctorService : IDoctorService
{
    private readonly IDoctorRepository _doctorRepo;
    private readonly ICacheService _cache;

    public DoctorService(IDoctorRepository doctorRepo, ICacheService cache)
    {
        _doctorRepo = doctorRepo;
        _cache = cache;
    }

    public async Task<IEnumerable<DoctorProfileDto>> GetDoctorsAsync(string? specialization, DateOnly? date)
    {
        var filterHash = $"{specialization}_{date}";
        var cacheKey = $"doctors:list:{filterHash}";
        var cached = await _cache.GetAsync<IEnumerable<DoctorProfileDto>>(cacheKey);
        if (cached != null) return cached;

        var doctors = await _doctorRepo.GetAllAsync(specialization, date);
        var result = doctors.Select(d => MapToDto(d)).ToList();
        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(5));
        return result;
    }

    public async Task<DoctorProfileDto?> GetDoctorByIdAsync(Guid id)
    {
        var cacheKey = $"doctors:{id}:profile";
        var cached = await _cache.GetAsync<DoctorProfileDto>(cacheKey);
        if (cached != null) return cached;

        var doctor = await _doctorRepo.GetByIdAsync(id);
        if (doctor == null) return null;
        var result = MapToDto(doctor);
        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));
        return result;
    }

    public async Task<DoctorProfileDto> UpdateProfileAsync(Guid userId, UpdateDoctorProfileRequest request)
    {
        var doctor = await _doctorRepo.GetByUserIdAsync(userId)
            ?? throw new InvalidOperationException("Doctor profile not found.");

        if (request.Specialization != null) doctor.Specialization = request.Specialization;
        if (request.Bio != null) doctor.Bio = request.Bio;
        if (request.ConsultationFee.HasValue) doctor.ConsultationFee = request.ConsultationFee.Value;

        var updated = await _doctorRepo.UpdateAsync(doctor);
        await _cache.RemoveByPatternAsync($"doctors:{doctor.Id}:*");
        await _cache.RemoveByPatternAsync("doctors:list:*");
        return MapToDto(updated);
    }

    public async Task<SlotDto> CreateSlotAsync(Guid userId, CreateSlotRequest request)
    {
        var doctor = await _doctorRepo.GetByUserIdAsync(userId)
            ?? throw new InvalidOperationException("Doctor profile not found.");

        var slot = new AvailabilitySlot
        {
            DoctorId = doctor.Id,
            Date = request.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        };
        var created = await _doctorRepo.CreateSlotAsync(slot);
        await _cache.RemoveByPatternAsync($"doctors:{doctor.Id}:slots:*");
        await _cache.RemoveByPatternAsync($"doctors:{doctor.Id}:profile");
        return new SlotDto
        {
            Id = created.Id,
            Date = created.Date,
            StartTime = created.StartTime,
            EndTime = created.EndTime,
            IsBooked = created.IsBooked
        };
    }

    public async Task DeleteSlotAsync(Guid userId, Guid slotId)
    {
        var doctor = await _doctorRepo.GetByUserIdAsync(userId)
            ?? throw new InvalidOperationException("Doctor profile not found.");
        var slot = await _doctorRepo.GetSlotByIdAsync(slotId)
            ?? throw new InvalidOperationException("Slot not found.");
        if (slot.DoctorId != doctor.Id) throw new UnauthorizedAccessException("Not your slot.");
        if (slot.IsBooked) throw new InvalidOperationException("Cannot delete a booked slot.");
        await _doctorRepo.DeleteSlotAsync(slotId);
        await _cache.RemoveByPatternAsync($"doctors:{doctor.Id}:slots:*");
    }

    public async Task ToggleAvailabilityAsync(Guid userId, bool isAvailable)
    {
        var doctor = await _doctorRepo.GetByUserIdAsync(userId)
            ?? throw new InvalidOperationException("Doctor profile not found.");
        doctor.IsAvailable = isAvailable;
        await _doctorRepo.UpdateAsync(doctor);
        await _cache.RemoveByPatternAsync($"doctors:{doctor.Id}:*");
        await _cache.RemoveByPatternAsync("doctors:list:*");
    }

    private DoctorProfileDto MapToDto(DoctorProfile d) => new()
    {
        Id = d.Id,
        UserId = d.UserId,
        FullName = d.User?.FullName ?? string.Empty,
        Email = d.User?.Email ?? string.Empty,
        Specialization = d.Specialization,
        Bio = d.Bio,
        ConsultationFee = d.ConsultationFee,
        IsAvailable = d.IsAvailable,
        UpcomingSlots = d.AvailabilitySlots
            .Where(s => !s.IsBooked && s.Date >= DateOnly.FromDateTime(DateTime.UtcNow))
            .Select(s => new SlotDto
            {
                Id = s.Id,
                Date = s.Date,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                IsBooked = s.IsBooked
            }).ToList()
    };
}