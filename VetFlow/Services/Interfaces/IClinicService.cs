using VetFlow.Models.Entities;

namespace VetFlow.Services.Interfaces;

public interface IClinicService
{
    Task<List<Clinic>> GetAllAsync(bool onlyActive = false);
    Task<Clinic?> GetByIdAsync(int id, bool includeDetails = false);
    Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic);
    Task<ServiceResult<Clinic>> UpdateAsync(Clinic clinic);
    Task<ServiceResult> DeleteAsync(int id);
}
