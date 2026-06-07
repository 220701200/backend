using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync()) return;

        // Admin
        var admin = new User
        {
            FullName = "Admin User",
            Email = "admin@consultation.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role = "Admin",
            Phone = "0000000000"
        };

        // Doctors
        var doc1User = new User
        {
            FullName = "Dr. Sarah Johnson",
            Email = "sarah.doctor@consultation.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123"),
            Role = "Doctor",
            Phone = "1111111111",
            DoctorProfile = new DoctorProfile
            {
                Specialization = "Cardiology",
                Bio = "Board-certified cardiologist with 10 years of experience.",
                ConsultationFee = 150.00m,
                IsAvailable = true
            }
        };
        var doc2User = new User
        {
            FullName = "Dr. Michael Chen",
            Email = "michael.doctor@consultation.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123"),
            Role = "Doctor",
            Phone = "2222222222",
            DoctorProfile = new DoctorProfile
            {
                Specialization = "Dermatology",
                Bio = "Specialist in skin conditions and cosmetic dermatology.",
                ConsultationFee = 120.00m,
                IsAvailable = true
            }
        };
        var doc3User = new User
        {
            FullName = "Dr. Emily Rodriguez",
            Email = "emily.doctor@consultation.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123"),
            Role = "Doctor",
            Phone = "3333333333",
            DoctorProfile = new DoctorProfile
            {
                Specialization = "Cardiology",
                Bio = "Interventional cardiologist focused on minimally invasive procedures.",
                ConsultationFee = 180.00m,
                IsAvailable = true
            }
        };

        // Patients
        var patient1 = new User
        {
            FullName = "John Patient",
            Email = "john.patient@consultation.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Patient@123"),
            Role = "Patient",
            Phone = "4444444444"
        };
        var patient2 = new User
        {
            FullName = "Jane Patient",
            Email = "jane.patient@consultation.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Patient@123"),
            Role = "Patient",
            Phone = "5555555555"
        };

        db.Users.AddRange(admin, doc1User, doc2User, doc3User, patient1, patient2);
        await db.SaveChangesAsync();

        // Add availability slots for doctors
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var dayAfter = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));

        var slots = new List<AvailabilitySlot>
        {
            new() { DoctorId = doc1User.DoctorProfile!.Id, Date = tomorrow, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(9, 30) },
            new() { DoctorId = doc1User.DoctorProfile!.Id, Date = tomorrow, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(10, 30) },
            new() { DoctorId = doc2User.DoctorProfile!.Id, Date = tomorrow, StartTime = new TimeOnly(11, 0), EndTime = new TimeOnly(11, 30) },
            new() { DoctorId = doc2User.DoctorProfile!.Id, Date = dayAfter, StartTime = new TimeOnly(14, 0), EndTime = new TimeOnly(14, 30) },
            new() { DoctorId = doc3User.DoctorProfile!.Id, Date = dayAfter, StartTime = new TimeOnly(15, 0), EndTime = new TimeOnly(15, 30) },
        };
        db.AvailabilitySlots.AddRange(slots);
        await db.SaveChangesAsync();
    }
}