using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly AppDbContext _db;
    public AppointmentRepository(AppDbContext db) => _db = db;

    public async Task<Appointment?> GetByIdAsync(Guid id)
        => await _db.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Slot)
            .Include(a => a.Session)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<IEnumerable<Appointment>> GetByUserIdAsync(Guid userId, string role, AppointmentStatus? status, int page, int pageSize)
    {
        var query = _db.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Slot)
            .Include(a => a.Session)
            .AsQueryable();

        if (role == "Patient")
            query = query.Where(a => a.PatientId == userId);
        else if (role == "Doctor")
        {
            var doctorProfile = await _db.DoctorProfiles.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctorProfile != null)
                query = query.Where(a => a.DoctorId == doctorProfile.Id);
        }

        if (status.HasValue)
            query = query.Where(a => a.Status == status);

        return await query.OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
    }

    public async Task<Appointment> CreateAsync(Appointment appointment)
    {
        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        return appointment;
    }

    public async Task<Appointment> UpdateAsync(Appointment appointment)
    {
        _db.Appointments.Update(appointment);
        await _db.SaveChangesAsync();
        return appointment;
    }
}