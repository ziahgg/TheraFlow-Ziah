using System.ComponentModel.DataAnnotations;
using TheraFlow.Scheduling.Domain;

namespace TheraFlow.Api.Contracts;

// --- Therapists ---

public record CreateTherapistRequest(
    [Required] string FullName,
    [Required] string LicenseNumber,
    [Required] Guid IdentityUserId);

public record TherapistResponse(Guid Id, string FullName, string LicenseNumber, Guid IdentityUserId)
{
    public static TherapistResponse From(Therapist t) => new(t.Id, t.FullName, t.LicenseNumber, t.IdentityUserId);
}

// --- Therapist availability ---

public record CreateAvailabilityRequest(
    [Required] DayOfWeek DayOfWeek,
    [Required] TimeOnly StartTime,
    [Required] TimeOnly EndTime);

public record AvailabilityResponse(Guid Id, Guid TherapistId, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime)
{
    public static AvailabilityResponse From(TherapistAvailability a) => new(a.Id, a.TherapistId, a.DayOfWeek, a.StartTime, a.EndTime);
}

// --- Patients ---

public record CreatePatientRequest(
    [Required] string FullName,
    [Required] DateOnly DateOfBirth,
    [Required, EmailAddress] string Email,
    string? Phone,
    [Required] Guid AssignedTherapistId);

public record UpdatePatientRequest(
    [Required] string FullName,
    [Required] DateOnly DateOfBirth,
    [Required, EmailAddress] string Email,
    string? Phone,
    [Required] Guid AssignedTherapistId);

public record PatientResponse(
    Guid Id, string FullName, DateOnly DateOfBirth, string Email, string? Phone, Guid AssignedTherapistId)
{
    public static PatientResponse From(Patient p) => new(p.Id, p.FullName, p.DateOfBirth, p.Email, p.Phone, p.AssignedTherapistId);
}

// --- Appointments ---

public record ScheduleAppointmentRequest(
    [Required] Guid TherapistId,
    [Required] Guid PatientId,
    [Required] DateTimeOffset StartUtc,
    [Required] DateTimeOffset EndUtc);

public record RescheduleAppointmentRequest(
    [Required] DateTimeOffset StartUtc,
    [Required] DateTimeOffset EndUtc);

public record CancelAppointmentRequest([Required] string Reason);

public record AppointmentResponse(
    Guid Id,
    Guid TherapistId,
    Guid PatientId,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    string Status,
    string? CancellationReason)
{
    public static AppointmentResponse From(Appointment a) => new(
        a.Id, a.TherapistId, a.PatientId, a.StartUtc, a.EndUtc, a.Status.ToString(), a.CancellationReason);
}
