namespace Application.DTOs.Auth;

public class RegisterRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Patient"; // Patient or Doctor
    public string Phone { get; set; } = string.Empty;
    // Doctor-only fields
    public string? Specialization { get; set; }
    public string? Bio { get; set; }
    public decimal? ConsultationFee { get; set; }
}