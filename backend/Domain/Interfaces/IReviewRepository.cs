using Domain.Entities;

namespace Domain.Interfaces;

public interface IReviewRepository
{
    Task<IEnumerable<Review>> GetByDoctorIdAsync(Guid doctorId, int page, int pageSize);
    Task<Review?> GetByAppointmentIdAsync(Guid appointmentId);
    Task<Review> CreateAsync(Review review);
}