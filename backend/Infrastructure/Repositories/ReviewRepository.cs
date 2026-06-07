using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly AppDbContext _db;
    public ReviewRepository(AppDbContext db) => _db = db;

    public async Task<IEnumerable<Review>> GetByDoctorIdAsync(Guid doctorId, int page, int pageSize)
        => await _db.Reviews
            .Include(r => r.Patient)
            .Include(r => r.Appointment).ThenInclude(a => a.Doctor)
            .Where(r => r.Appointment.DoctorId == doctorId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

    public async Task<Review?> GetByAppointmentIdAsync(Guid appointmentId)
        => await _db.Reviews.FirstOrDefaultAsync(r => r.AppointmentId == appointmentId);

    public async Task<Review> CreateAsync(Review review)
    {
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();
        return review;
    }
}