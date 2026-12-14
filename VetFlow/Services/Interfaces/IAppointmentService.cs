using VetFlow.Models.DTOs;
using VetFlow.Models.Entities;
using VetFlow.Models.Enums;

namespace VetFlow.Services.Interfaces;

public interface IAppointmentService
{
    Task<List<Appointment>> GetAppointmentsAsync(
        string currentUserId,
        bool isAdmin,
        int? veterinarianId = null,
        AppointmentStatus? status = null);

    Task<(Appointment? Appointment, bool Forbidden)> GetByIdAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin,
        int? currentVetId = null);

    Task<List<VeterinarianAvailableSlotsDto>> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        int? veterinarianId = null);

    Task<(ServiceResult<Appointment> Result, bool Forbidden)> CreateAppointmentAsync(
        string currentUserId,
        bool isAdmin,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime startTime,
        string? ownerNotes);

    Task<(ServiceResult<Appointment> Result, bool Forbidden)> UpdateAppointmentAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime startTime,
        string? ownerNotes);

    Task<(ServiceResult Result, bool Forbidden)> CancelAppointmentAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin);

    Task<(ServiceResult Result, bool Forbidden)> DeleteAppointmentAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin);

    Task<(ServiceResult Result, bool Forbidden)> ApproveAppointmentAsync(
        int appointmentId,
        bool isAdmin,
        int? currentVetId);

    Task<(ServiceResult Result, bool Forbidden)> RejectAppointmentAsync(
        int appointmentId,
        bool isAdmin,
        int? currentVetId);

    Task<(ServiceResult Result, bool Forbidden)> CompleteAppointmentAsync(
        int appointmentId,
        bool isAdmin,
        int? currentVetId,
        string examinationNote);
}
