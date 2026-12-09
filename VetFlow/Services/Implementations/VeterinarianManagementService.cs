using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Services.Interfaces;

namespace VetFlow.Services.Implementations;

public class VeterinarianManagementService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianManagementService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (onlyActive)
        {
            query = query.Where(v => v.IsActive && v.Clinic!.IsActive);
        }

        return await query
            .OrderBy(v => v.Clinic!.Name)
            .ThenBy(v => v.User!.FullName)
            .ToListAsync();
    }

    public async Task<Veterinarian?> GetByIdAsync(int id)
    {
        return await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Veterinarian?> GetByUserIdAsync(string userId)
    {
        return await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public async Task<ServiceResult<Veterinarian>> CreateAsync(
        string fullName,
        string email,
        string password,
        string? phoneNumber,
        int clinicId,
        string title,
        string specialties,
        string? bio,
        bool isActive,
        IEnumerable<int> selectedServiceIds)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == clinicId);
        if (!clinicExists)
        {
            return ServiceResult<Veterinarian>.Fail("Seçilen klinik bulunamadı.");
        }

        var trimmedEmail = email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(trimmedEmail);
        if (existingUser is not null)
        {
            return ServiceResult<Veterinarian>.Fail("Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut.");
        }

        var user = new ApplicationUser
        {
            UserName = trimmedEmail,
            Email = trimmedEmail,
            FullName = fullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            EmailConfirmed = true
        };

        var createUserResult = await _userManager.CreateAsync(user, password);
        if (!createUserResult.Succeeded)
        {
            var errors = string.Join(" ", createUserResult.Errors.Select(e => e.Description));
            return ServiceResult<Veterinarian>.Fail($"Kullanıcı hesabı oluşturulamadı: {errors}");
        }

        await _userManager.AddToRoleAsync(user, Roles.Veterinarian);

        var vet = new Veterinarian
        {
            UserId = user.Id,
            ClinicId = clinicId,
            Title = title.Trim(),
            Specialties = specialties.Trim(),
            Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim(),
            IsActive = isActive
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        var validServiceIds = await GetValidClinicServiceIdsAsync(clinicId, selectedServiceIds);
        foreach (var serviceId in validServiceIds)
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();
        return ServiceResult<Veterinarian>.Ok(vet);
    }

    public async Task<ServiceResult<Veterinarian>> UpdateAsync(
        int id,
        string fullName,
        string? phoneNumber,
        int clinicId,
        string title,
        string specialties,
        string? bio,
        bool isActive,
        IEnumerable<int> selectedServiceIds)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return ServiceResult<Veterinarian>.Fail("Güncellenecek veteriner hekim bulunamadı.");
        }

        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == clinicId);
        if (!clinicExists)
        {
            return ServiceResult<Veterinarian>.Fail("Seçilen klinik bulunamadı.");
        }

        if (vet.User is not null)
        {
            vet.User.FullName = fullName.Trim();
            vet.User.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
            await _userManager.UpdateAsync(vet.User);
        }

        vet.ClinicId = clinicId;
        vet.Title = title.Trim();
        vet.Specialties = specialties.Trim();
        vet.Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        vet.IsActive = isActive;

        var validServiceIds = await GetValidClinicServiceIdsAsync(clinicId, selectedServiceIds);

        _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
        foreach (var serviceId in validServiceIds)
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();
        return ServiceResult<Veterinarian>.Ok(vet);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Appointments)
            .Include(v => v.User)
                .ThenInclude(u => u!.Pets)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return ServiceResult.Fail("Silinecek veteriner hekim bulunamadı.");
        }

        if (vet.Appointments.Any())
        {
            return ServiceResult.Fail("Bu hekime ait randevu kayıtları bulunduğu için silinemez. Bunun yerine hekimi pasif yapabilirsiniz.");
        }

        var user = vet.User;
        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();

        if (user is not null && !user.Pets.Any() && !await _userManager.IsInRoleAsync(user, Roles.Admin))
        {
            await _userManager.DeleteAsync(user);
        }

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(
        int veterinarianId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime)
    {
        if (endTime <= startTime)
        {
            return ServiceResult<VetAvailability>.Fail("Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null)
        {
            return ServiceResult<VetAvailability>.Fail("Veteriner hekim bulunamadı.");
        }

        if (vet.Clinic is not null && (startTime < vet.Clinic.OpenTime || endTime > vet.Clinic.CloseTime))
        {
            return ServiceResult<VetAvailability>.Fail(
                $"Müsaitlik saatleri bağlı olunan kliniğin çalışma saatleri ({vet.Clinic.OpenTime:HH:mm} - {vet.Clinic.CloseTime:HH:mm}) içinde olmalıdır.");
        }

        var overlaps = vet.Availabilities.Any(a =>
            a.DayOfWeek == dayOfWeek &&
            a.StartTime < endTime &&
            startTime < a.EndTime);

        if (overlaps)
        {
            return ServiceResult<VetAvailability>.Fail("Seçilen gün için mevcut bir müsaitlik aralığıyla çakışma var.");
        }

        var availability = new VetAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime
        };

        _context.VetAvailabilities.Add(availability);
        await _context.SaveChangesAsync();

        return ServiceResult<VetAvailability>.Ok(availability);
    }

    public async Task<ServiceResult> DeleteAvailabilityAsync(int veterinarianId, int availabilityId)
    {
        var availability = await _context.VetAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId);

        if (availability is null)
        {
            return ServiceResult.Fail("Silinecek müsaitlik kaydı bulunamadı.");
        }

        _context.VetAvailabilities.Remove(availability);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<List<int>> GetValidClinicServiceIdsAsync(int clinicId, IEnumerable<int> selectedServiceIds)
    {
        var ids = selectedServiceIds.Distinct().ToList();
        if (!ids.Any())
        {
            return new List<int>();
        }

        return await _context.Services
            .Where(s => s.ClinicId == clinicId && ids.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();
    }
}
