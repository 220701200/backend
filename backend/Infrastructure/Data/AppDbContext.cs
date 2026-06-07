using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();
    public DbSet<AvailabilitySlot> AvailabilitySlots => Set<AvailabilitySlot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ConsultationSession> ConsultationSessions => Set<ConsultationSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // User
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Role).HasConversion<string>();
        });

        // DoctorProfile - 1:1 with User
        modelBuilder.Entity<DoctorProfile>(e =>
        {
            e.HasKey(d => d.Id);
            e.HasOne(d => d.User)
             .WithOne(u => u.DoctorProfile)
             .HasForeignKey<DoctorProfile>(d => d.UserId);
        });

        // AvailabilitySlot
        modelBuilder.Entity<AvailabilitySlot>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasOne(s => s.Doctor)
             .WithMany(d => d.AvailabilitySlots)
             .HasForeignKey(s => s.DoctorId);
        });

        // Appointment
        modelBuilder.Entity<Appointment>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.PatientId);
            e.HasIndex(a => a.DoctorId);
            e.HasIndex(a => a.Status);
            e.Property(a => a.Status).HasConversion<string>();
            e.HasOne(a => a.Patient)
             .WithMany(u => u.PatientAppointments)
             .HasForeignKey(a => a.PatientId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Doctor)
             .WithMany(d => d.Appointments)
             .HasForeignKey(a => a.DoctorId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Slot)
             .WithOne(s => s.Appointment)
             .HasForeignKey<Appointment>(a => a.SlotId);
        });

        // ConsultationSession
        modelBuilder.Entity<ConsultationSession>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasOne(s => s.Appointment)
             .WithOne(a => a.Session)
             .HasForeignKey<ConsultationSession>(s => s.AppointmentId);
        });

        // ChatMessage - cascade delete when session deleted
        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.HasKey(m => m.Id);
            e.HasOne(m => m.Session)
             .WithMany(s => s.ChatMessages)
             .HasForeignKey(m => m.SessionId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Sender)
             .WithMany(u => u.ChatMessages)
             .HasForeignKey(m => m.SenderId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // Notification
        modelBuilder.Entity<Notification>(e =>
        {
            e.HasKey(n => n.Id);
            e.HasOne(n => n.User)
             .WithMany(u => u.Notifications)
             .HasForeignKey(n => n.UserId);
        });

        // Review
        modelBuilder.Entity<Review>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasOne(r => r.Appointment)
             .WithOne(a => a.Review)
             .HasForeignKey<Review>(r => r.AppointmentId);
            e.HasOne(r => r.Patient)
             .WithMany(u => u.Reviews)
             .HasForeignKey(r => r.PatientId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}