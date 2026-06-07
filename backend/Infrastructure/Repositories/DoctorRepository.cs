using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class DoctorRepository : IDoctorRepository
{
    private readonly AppDbContext _db;
    public DoctorRepository(AppDbContext db) => _db = db;

    public async Task<IEnumerable<DoctorProfile>> GetAllAsync(string? specialization, DateOnly? availableDate)
    {
        var query = _db.DoctorProfiles
            .Include(d => d.User)
            .Include(d => d.AvailabilitySlots)
            .AsQueryable();

        if (!string.IsNullOrEmpty(specialization))
            query = query.Where(d => d.Specialization.ToLower().Contains(specialization.ToLower()));

        if (availableDate.HasValue)
            query = query.Where(d => d.AvailabilitySlots.Any(s => s.Date == availableDate && !s.IsBooked));

        return await query.ToListAsync();
    }

    public async Task<DoctorProfile?> GetByIdAsync(Guid id)
        => await _db.DoctorProfiles
            .Include(d => d.User)
            .Include(d => d.AvailabilitySlots)
            .FirstOrDefaultAsync(d => d.Id == id);

    public async Task<DoctorProfile?> GetByUserIdAsync(Guid userId)
        => await _db.DoctorProfiles
            .Include(d => d.User)
            .Include(d => d.AvailabilitySlots)
            .FirstOrDefaultAsync(d => d.UserId == userId);

    public async Task<DoctorProfile> CreateAsync(DoctorProfile profile)
    {
        _db.DoctorProfiles.Add(profile);
        await _db.SaveChangesAsync();
        return profile;
    }

    public async Task<DoctorProfile> UpdateAsync(DoctorProfile profile)
    {
        _db.DoctorProfiles.Update(profile);
        await _db.SaveChangesAsync();
        return profile;
    }

    public async Task<IEnumerable<AvailabilitySlot>> GetSlotsByDoctorIdAsync(Guid doctorId, DateOnly? date)
    {
        var query = _db.AvailabilitySlots.Where(s => s.DoctorId == doctorId);
        if (date.HasValue) query = query.Where(s => s.Date == date);
        return await query.ToListAsync();
    }

    public async Task<AvailabilitySlot?> GetSlotByIdAsync(Guid slotId)
        => await _db.AvailabilitySlots.FindAsync(slotId);

    public async Task<AvailabilitySlot> CreateSlotAsync(AvailabilitySlot slot)
    {
        var existing = await _db.AvailabilitySlots.FindAsync(slot.Id);
        if (existing != null)
        {
            _db.AvailabilitySlots.Update(slot);
        }
        else
        {
            _db.AvailabilitySlots.Add(slot);
        }
        await _db.SaveChangesAsync();
        return slot;
    }

    public async Task DeleteSlotAsync(Guid slotId)
    {
        var slot = await _db.AvailabilitySlots.FindAsync(slotId);
        if (slot != null) { _db.AvailabilitySlots.Remove(slot); await _db.SaveChangesAsync(); }
    }
}