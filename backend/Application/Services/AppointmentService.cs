using Application.Common;
using Application.DTOs.Appointments;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public interface IAppointmentService
{
    Task<AppointmentDto> BookAsync(Guid patientId, BookAppointmentRequest request);
    Task<IEnumerable<AppointmentDto>> GetMyAppointmentsAsync(Guid userId, string role, AppointmentStatus? status, int page, int pageSize);
    Task<AppointmentDto?> GetByIdAsync(Guid id, Guid userId);
    Task<AppointmentDto> ConfirmAsync(Guid appointmentId, Guid doctorUserId);
    Task<AppointmentDto> CancelAsync(Guid appointmentId, Guid userId, string role);
    Task<AppointmentDto> StartSessionAsync(Guid appointmentId, Guid doctorUserId);
    Task<AppointmentDto> EndSessionAsync(Guid appointmentId, Guid doctorUserId);
}

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointmentRepo;
    private readonly IDoctorRepository _doctorRepo;
    private readonly ISessionRepository _sessionRepo;
    private readonly IUserRepository _userRepo;
    private readonly IMessagePublisher _publisher;

    public AppointmentService(
        IAppointmentRepository appointmentRepo,
        IDoctorRepository doctorRepo,
        ISessionRepository sessionRepo,
        IUserRepository userRepo,
        IMessagePublisher publisher)
    {
        _appointmentRepo = appointmentRepo;
        _doctorRepo = doctorRepo;
        _sessionRepo = sessionRepo;
        _userRepo = userRepo;
        _publisher = publisher;
    }

    public async Task<AppointmentDto> BookAsync(Guid patientId, BookAppointmentRequest request)
    {
        var slot = await _doctorRepo.GetSlotByIdAsync(request.SlotId)
            ?? throw new InvalidOperationException("Slot not found.");
        if (slot.IsBooked) throw new InvalidOperationException("Slot already booked.");
        if (slot.DoctorId != (await _doctorRepo.GetByIdAsync(request.DoctorId))!.Id)
            throw new InvalidOperationException("Slot does not belong to this doctor.");

        slot.IsBooked = true;
        await _doctorRepo.CreateSlotAsync(slot); // update via repo

        var appointment = new Appointment
        {
            PatientId = patientId,
            DoctorId = request.DoctorId,
            SlotId = request.SlotId,
            Notes = request.Notes
        };
        var created = await _appointmentRepo.CreateAsync(appointment);

        var patient = await _userRepo.GetByIdAsync(patientId);
        var doctor = await _doctorRepo.GetByIdAsync(request.DoctorId);

        await _publisher.PublishAsync("appointment.exchange", "appointment.booked", new AppointmentBookedEvent
        {
            AppointmentId = created.Id,
            PatientId = patientId,
            PatientName = patient!.FullName,
            DoctorId = request.DoctorId,
            DoctorUserId = doctor!.UserId,
            SlotDate = slot.Date.ToString(),
            SlotTime = slot.StartTime.ToString()
        });

        return await MapToDtoAsync(created);
    }

    public async Task<IEnumerable<AppointmentDto>> GetMyAppointmentsAsync(Guid userId, string role, AppointmentStatus? status, int page, int pageSize)
    {
        var list = await _appointmentRepo.GetByUserIdAsync(userId, role, status, page, pageSize);
        var tasks = list.Select(a => MapToDtoAsync(a));
        return await Task.WhenAll(tasks);
    }

    public async Task<AppointmentDto?> GetByIdAsync(Guid id, Guid userId)
    {
        var a = await _appointmentRepo.GetByIdAsync(id);
        if (a == null) return null;
        return await MapToDtoAsync(a);
    }

    public async Task<AppointmentDto> ConfirmAsync(Guid appointmentId, Guid doctorUserId)
    {
        var doctor = await _doctorRepo.GetByUserIdAsync(doctorUserId)
            ?? throw new UnauthorizedAccessException();
        var appointment = await _appointmentRepo.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException("Appointment not found.");
        if (appointment.DoctorId != doctor.Id) throw new UnauthorizedAccessException();
        appointment.Status = AppointmentStatus.Confirmed;
        var updated = await _appointmentRepo.UpdateAsync(appointment);
        var patient = await _userRepo.GetByIdAsync(appointment.PatientId);
        await _publisher.PublishAsync("appointment.exchange", "appointment.confirmed", new AppointmentConfirmedEvent
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            DoctorName = doctor.User?.FullName ?? ""
        });
        return await MapToDtoAsync(updated);
    }

    public async Task<AppointmentDto> CancelAsync(Guid appointmentId, Guid userId, string role)
    {
        var appointment = await _appointmentRepo.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException("Appointment not found.");
        appointment.Status = AppointmentStatus.Cancelled;
        var updated = await _appointmentRepo.UpdateAsync(appointment);
        var doctor = await _doctorRepo.GetByIdAsync(appointment.DoctorId);
        await _publisher.PublishAsync("appointment.exchange", "appointment.cancelled", new AppointmentCancelledEvent
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            DoctorUserId = doctor!.UserId,
            CancelledBy = role
        });
        return await MapToDtoAsync(updated);
    }

    public async Task<AppointmentDto> StartSessionAsync(Guid appointmentId, Guid doctorUserId)
    {
        var doctor = await _doctorRepo.GetByUserIdAsync(doctorUserId)
            ?? throw new UnauthorizedAccessException();
        var appointment = await _appointmentRepo.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException("Appointment not found.");
        if (appointment.DoctorId != doctor.Id) throw new UnauthorizedAccessException();
        appointment.Status = AppointmentStatus.InProgress;
        await _appointmentRepo.UpdateAsync(appointment);
        await _sessionRepo.CreateAsync(new ConsultationSession { AppointmentId = appointmentId });
        return await MapToDtoAsync(appointment);
    }

    public async Task<AppointmentDto> EndSessionAsync(Guid appointmentId, Guid doctorUserId)
    {
        var doctor = await _doctorRepo.GetByUserIdAsync(doctorUserId)
            ?? throw new UnauthorizedAccessException();
        var appointment = await _appointmentRepo.GetByIdAsync(appointmentId)
            ?? throw new InvalidOperationException("Appointment not found.");
        if (appointment.DoctorId != doctor.Id) throw new UnauthorizedAccessException();
        var session = await _sessionRepo.GetByAppointmentIdAsync(appointmentId)
            ?? throw new InvalidOperationException("Session not found.");
        session.EndedAt = DateTime.UtcNow;
        await _sessionRepo.UpdateAsync(session);
        appointment.Status = AppointmentStatus.Completed;
        await _appointmentRepo.UpdateAsync(appointment);
        await _publisher.PublishAsync("appointment.exchange", "consultation.completed", new ConsultationCompletedEvent
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            SessionId = session.Id
        });
        return await MapToDtoAsync(appointment);
    }

    private async Task<AppointmentDto> MapToDtoAsync(Appointment a)
    {
        var session = await _sessionRepo.GetByAppointmentIdAsync(a.Id);
        return new AppointmentDto
        {
            Id = a.Id,
            PatientId = a.PatientId,
            PatientName = a.Patient?.FullName ?? "",
            DoctorId = a.DoctorId,
            DoctorName = a.Doctor?.User?.FullName ?? "",
            SlotId = a.SlotId,
            SlotDate = a.Slot?.Date ?? default,
            SlotStart = a.Slot?.StartTime ?? default,
            SlotEnd = a.Slot?.EndTime ?? default,
            Status = a.Status.ToString(),
            Notes = a.Notes,
            CreatedAt = a.CreatedAt,
            SessionId = session?.Id
        };
    }
}