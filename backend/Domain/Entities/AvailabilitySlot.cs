namespace Domain.Entities;

public class AvailabilitySlot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DoctorId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsBooked { get; set; } = false;

    public DoctorProfile Doctor { get; set; } = null!;
    public Appointment? Appointment { get; set; }
}