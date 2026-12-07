using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Services.Interfaces;

namespace VetFlow.Services.Implementations;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly ApplicationDbContext _context;

    public ServiceCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Service>> GetAllAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        if (onlyActive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<Service?> GetByIdAsync(int id)
    {
        return await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Include(s => s.VeterinarianServices)
                .ThenInclude(vs => vs.Veterinarian)
                    .ThenInclude(v => v!.User)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<ServiceResult<Service>> CreateAsync(Service service)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == service.ClinicId);
        if (!clinicExists)
        {
            return ServiceResult<Service>.Fail("Seçilen klinik bulunamadı.");
        }

        service.Name = service.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(service.Description) ? null : service.Description.Trim();

        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        return ServiceResult<Service>.Ok(service);
    }

    public async Task<ServiceResult<Service>> UpdateAsync(Service service)
    {
        var existing = await _context.Services.FindAsync(service.Id);
        if (existing is null)
        {
            return ServiceResult<Service>.Fail("Güncellenecek hizmet bulunamadı.");
        }

        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == service.ClinicId);
        if (!clinicExists)
        {
            return ServiceResult<Service>.Fail("Seçilen klinik bulunamadı.");
        }

        existing.ClinicId = service.ClinicId;
        existing.Name = service.Name.Trim();
        existing.Description = string.IsNullOrWhiteSpace(service.Description) ? null : service.Description.Trim();
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        existing.IsActive = service.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult<Service>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var service = await _context.Services
            .Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
        {
            return ServiceResult.Fail("Silinecek hizmet bulunamadı.");
        }

        if (service.Appointments.Any())
        {
            return ServiceResult.Fail("Bu hizmete ait randevu kayıtları bulunduğu için silinemez. Bunun yerine hizmeti pasif yapabilirsiniz.");
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
