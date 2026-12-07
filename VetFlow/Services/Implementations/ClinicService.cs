using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Services.Interfaces;

namespace VetFlow.Services.Implementations;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _context;

    public ClinicService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Clinic>> GetAllAsync(bool onlyActive = false)
    {
        var query = _context.Clinics
            .AsNoTracking()
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .AsQueryable();

        if (onlyActive)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<Clinic?> GetByIdAsync(int id, bool includeDetails = false)
    {
        var query = _context.Clinics.AsNoTracking().AsQueryable();

        if (includeDetails)
        {
            query = query
                .Include(c => c.Services.OrderBy(s => s.Name))
                .Include(c => c.Veterinarians)
                    .ThenInclude(v => v.User);
        }

        return await query.FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic)
    {
        if (clinic.CloseTime <= clinic.OpenTime)
        {
            return ServiceResult<Clinic>.Fail("Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        clinic.Name = clinic.Name.Trim();
        clinic.Address = clinic.Address.Trim();
        clinic.Phone = clinic.Phone.Trim();
        clinic.Email = string.IsNullOrWhiteSpace(clinic.Email) ? null : clinic.Email.Trim();

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        return ServiceResult<Clinic>.Ok(clinic);
    }

    public async Task<ServiceResult<Clinic>> UpdateAsync(Clinic clinic)
    {
        if (clinic.CloseTime <= clinic.OpenTime)
        {
            return ServiceResult<Clinic>.Fail("Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        var existing = await _context.Clinics.FindAsync(clinic.Id);
        if (existing is null)
        {
            return ServiceResult<Clinic>.Fail("Güncellenecek klinik bulunamadı.");
        }

        existing.Name = clinic.Name.Trim();
        existing.Address = clinic.Address.Trim();
        existing.Phone = clinic.Phone.Trim();
        existing.Email = string.IsNullOrWhiteSpace(clinic.Email) ? null : clinic.Email.Trim();
        existing.OpenTime = clinic.OpenTime;
        existing.CloseTime = clinic.CloseTime;
        existing.IsActive = clinic.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult<Clinic>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .Include(c => c.Appointments)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic is null)
        {
            return ServiceResult.Fail("Silinecek klinik bulunamadı.");
        }

        if (clinic.Services.Any() || clinic.Veterinarians.Any() || clinic.Appointments.Any())
        {
            return ServiceResult.Fail("Bu kliniğe bağlı hizmet, veteriner veya randevu kayıtları bulunduğu için silinemez. Bunun yerine kliniği pasif yapabilirsiniz.");
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
