using VetFlow.Models.DTOs;

namespace VetFlow.Services.Interfaces;

public interface IReportService
{
    Task<List<VeterinarianSummaryDto>> GetVeterinariansReportAsync(
        int? clinicId = null,
        string? specialty = null,
        int? serviceId = null);

    Task<(PetVaccinationReportDto? Report, bool Forbidden)> GetPetVaccinationReportAsync(
        int petId,
        string currentUserId,
        bool isAdminOrVet);

    Task<ServiceRevenueReportDto> GetServiceRevenueReportAsync(
        int? clinicId = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null);
}
