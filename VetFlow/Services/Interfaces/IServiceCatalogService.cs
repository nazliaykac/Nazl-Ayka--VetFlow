using VetFlow.Models.Entities;

namespace VetFlow.Services.Interfaces;

public interface IServiceCatalogService
{
    Task<List<Service>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<Service?> GetByIdAsync(int id);
    Task<ServiceResult<Service>> CreateAsync(Service service);
    Task<ServiceResult<Service>> UpdateAsync(Service service);
    Task<ServiceResult> DeleteAsync(int id);
}
