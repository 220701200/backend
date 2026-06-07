using Domain.Entities;

namespace Domain.Interfaces;

public interface IDoctorRepository
{
    Task<IEnumerable<DoctorProfile>> GetAllAsync(string? specialization, DateOnly? availableDate);
    Task<DoctorProfile?> GetByIdAsync(Guid id);
    Task<DoctorProfile?> GetByUserIdAsync(Guid userId);
    Task<DoctorProfile> CreateAsync(DoctorProfile profile);
    Task<DoctorProfile> UpdateAsync(DoctorProfile profile);
    Task<IEnumerable<AvailabilitySlot>> GetSlotsByDoctorIdAsync(Guid doctorId, DateOnly? date);
    Task<AvailabilitySlot?> GetSlotByIdAsync(Guid slotId);
    Task<AvailabilitySlot> CreateSlotAsync(AvailabilitySlot slot);
    Task DeleteSlotAsync(Guid slotId);
}