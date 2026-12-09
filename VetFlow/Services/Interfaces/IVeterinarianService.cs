using VetFlow.Models.Entities;

namespace VetFlow.Services.Interfaces;

public interface IVeterinarianService
{
    Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<Veterinarian?> GetByIdAsync(int id);
    Task<Veterinarian?> GetByUserIdAsync(string userId);

    Task<ServiceResult<Veterinarian>> CreateAsync(
        string fullName,
        string email,
        string password,
        string? phoneNumber,
        int clinicId,
        string title,
        string specialties,
        string? bio,
        bool isActive,
        IEnumerable<int> selectedServiceIds);

    Task<ServiceResult<Veterinarian>> UpdateAsync(
        int id,
        string fullName,
        string? phoneNumber,
        int clinicId,
        string title,
        string specialties,
        string? bio,
        bool isActive,
        IEnumerable<int> selectedServiceIds);

    Task<ServiceResult> DeleteAsync(int id);

    Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(
        int veterinarianId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime);

    Task<ServiceResult> DeleteAvailabilityAsync(int veterinarianId, int availabilityId);
}
