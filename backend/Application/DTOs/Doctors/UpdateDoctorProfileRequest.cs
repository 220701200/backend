namespace Application.DTOs.Doctors;

public class UpdateDoctorProfileRequest
{
    public string? Specialization { get; set; }
    public string? Bio { get; set; }
    public decimal? ConsultationFee { get; set; }
}

public class CreateSlotRequest
{
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public class ToggleAvailabilityRequest
{
    public bool IsAvailable { get; set; }
}