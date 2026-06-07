using Application.DTOs.Reviews;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public interface IReviewService
{
    Task<ReviewDto> CreateReviewAsync(Guid appointmentId, Guid patientId, CreateReviewRequest request);
    Task<IEnumerable<ReviewDto>> GetDoctorReviewsAsync(Guid doctorId, int page, int pageSize);
}

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepo;
    private readonly IAppointmentRepository _appointmentRepo;

    public ReviewService(IReviewRepository reviewRepo, IAppointmentRepository appointmentRepo)
    {
        _reviewRepo = reviewRepo;
        _appointmentRepo = appointmentRepo;
    }

    public async Task<ReviewDto> CreateReviewAsync(Guid appointmentId, Guid patientId, CreateReviewRequest request)
    {
        var appointment = await _appointmentRepo.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException("Appointment not found.");
        if (appointment.PatientId != patientId) throw new UnauthorizedAccessException();
        if (appointment.Status != AppointmentStatus.Completed)
            throw new InvalidOperationException("Can only review completed appointments.");
        var existing = await _reviewRepo.GetByAppointmentIdAsync(appointmentId);
        if (existing != null) throw new InvalidOperationException("Already reviewed.");

        var review = new Review
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            Rating = request.Rating,
            Comment = request.Comment
        };
        var created = await _reviewRepo.CreateAsync(review);
        return new ReviewDto
        {
            Id = created.Id,
            AppointmentId = created.AppointmentId,
            PatientName = appointment.Patient?.FullName ?? "",
            Rating = created.Rating,
            Comment = created.Comment,
            CreatedAt = created.CreatedAt
        };
    }

    public async Task<IEnumerable<ReviewDto>> GetDoctorReviewsAsync(Guid doctorId, int page, int pageSize)
    {
        var reviews = await _reviewRepo.GetByDoctorIdAsync(doctorId, page, pageSize);
        return reviews.Select(r => new ReviewDto
        {
            Id = r.Id,
            AppointmentId = r.AppointmentId,
            PatientName = r.Patient?.FullName ?? "",
            Rating = r.Rating,
            Comment = r.Comment,
            CreatedAt = r.CreatedAt
        });
    }
}