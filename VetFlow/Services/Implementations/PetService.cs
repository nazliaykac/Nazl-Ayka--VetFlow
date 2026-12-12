using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Services.Interfaces;

namespace VetFlow.Services.Implementations;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;

    public PetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Pet>> GetPetsForUserAsync(string userId, bool isAdminOrVet, string? search = null)
    {
        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .AsQueryable();

        if (!isAdminOrVet)
        {
            query = query.Where(p => p.OwnerId == userId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Species.ToLower().Contains(term) ||
                p.Breed.ToLower().Contains(term) ||
                (p.Owner != null && p.Owner.FullName.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<(Pet? Pet, bool Forbidden)> GetPetByIdAsync(int petId, string userId, bool isAdminOrVet)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations.OrderByDescending(v => v.AdministeredDate))
            .Include(p => p.Appointments.OrderByDescending(a => a.StartTime))
                .ThenInclude(a => a.Service)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
                    .ThenInclude(v => v!.User)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return (null, false);
        }

        if (!isAdminOrVet && pet.OwnerId != userId)
        {
            return (null, true);
        }

        return (pet, false);
    }

    public async Task<Pet?> FindPetByNameForUserAsync(string userId, string petName)
    {
        var normalized = petName.Trim().ToLower();
        return await _context.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations.OrderByDescending(v => v.AdministeredDate))
            .FirstOrDefaultAsync(p => p.OwnerId == userId && p.Name.ToLower() == normalized);
    }

    public async Task<ServiceResult<Pet>> CreatePetAsync(Pet pet, string ownerId)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (pet.BirthDate > today)
        {
            return ServiceResult<Pet>.Fail("Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        pet.OwnerId = ownerId;
        pet.Name = pet.Name.Trim();
        pet.Species = pet.Species.Trim();
        pet.Breed = pet.Breed.Trim();
        pet.CreatedAt = DateTime.UtcNow;

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        return ServiceResult<Pet>.Ok(pet);
    }

    public async Task<(ServiceResult<Pet> Result, bool Forbidden)> UpdatePetAsync(Pet pet, string userId, bool isAdmin)
    {
        var existing = await _context.Pets.FirstOrDefaultAsync(p => p.Id == pet.Id);
        if (existing is null)
        {
            return (ServiceResult<Pet>.Fail("Güncellenecek evcil hayvan bulunamadı."), false);
        }

        if (!isAdmin && existing.OwnerId != userId)
        {
            return (ServiceResult<Pet>.Fail("Bu evcil hayvanı düzenleme yetkiniz yok."), true);
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (pet.BirthDate > today)
        {
            return (ServiceResult<Pet>.Fail("Doğum tarihi bugünden ileri bir tarih olamaz."), false);
        }

        existing.Name = pet.Name.Trim();
        existing.Species = pet.Species.Trim();
        existing.Breed = pet.Breed.Trim();
        existing.BirthDate = pet.BirthDate;
        existing.WeightKg = pet.WeightKg;
        existing.PhotoPath = pet.PhotoPath;

        await _context.SaveChangesAsync();
        return (ServiceResult<Pet>.Ok(existing), false);
    }

    public async Task<(ServiceResult Result, bool Forbidden, string? DeletedPhotoPath)> DeletePetAsync(
        int petId,
        string userId,
        bool isAdmin)
    {
        var pet = await _context.Pets
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return (ServiceResult.Fail("Silinecek evcil hayvan bulunamadı."), false, null);
        }

        if (!isAdmin && pet.OwnerId != userId)
        {
            return (ServiceResult.Fail("Bu evcil hayvanı silme yetkiniz yok."), true, null);
        }

        if (pet.Appointments.Any())
        {
            return (ServiceResult.Fail("Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez."), false, null);
        }

        var photoPath = pet.PhotoPath;
        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();

        return (ServiceResult.Ok(), false, photoPath);
    }

    public async Task<List<Vaccination>> GetVaccinationsForUserAsync(string userId, bool isAdminOrVet, int? petId = null)
    {
        var query = _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p!.Owner)
            .AsQueryable();

        if (!isAdminOrVet)
        {
            query = query.Where(v => v.Pet!.OwnerId == userId);
        }

        if (petId.HasValue)
        {
            query = query.Where(v => v.PetId == petId.Value);
        }

        return await query
            .OrderByDescending(v => v.AdministeredDate)
            .ThenBy(v => v.NextDueDate)
            .ToListAsync();
    }

    public async Task<(Vaccination? Vaccination, bool Forbidden)> GetVaccinationByIdAsync(
        int vaccinationId,
        string userId,
        bool isAdminOrVet)
    {
        var vaccination = await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p!.Owner)
            .FirstOrDefaultAsync(v => v.Id == vaccinationId);

        if (vaccination is null)
        {
            return (null, false);
        }

        if (!isAdminOrVet && vaccination.Pet?.OwnerId != userId)
        {
            return (null, true);
        }

        return (vaccination, false);
    }

    public async Task<(ServiceResult<Vaccination> Result, bool Forbidden)> AddVaccinationAsync(
        Vaccination vaccination,
        string userId,
        bool isAdminOrVet)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == vaccination.PetId);
        if (pet is null)
        {
            return (ServiceResult<Vaccination>.Fail("Evcil hayvan bulunamadı."), false);
        }

        if (!isAdminOrVet && pet.OwnerId != userId)
        {
            return (ServiceResult<Vaccination>.Fail("Bu evcil hayvana aşı kaydı ekleme yetkiniz yok."), true);
        }

        if (vaccination.NextDueDate.HasValue && vaccination.NextDueDate.Value < vaccination.AdministeredDate)
        {
            return (ServiceResult<Vaccination>.Fail("Bir sonraki doz tarihi, yapıldığı tarihten önce olamaz."), false);
        }

        vaccination.VaccineName = vaccination.VaccineName.Trim();
        vaccination.Notes = string.IsNullOrWhiteSpace(vaccination.Notes) ? null : vaccination.Notes.Trim();

        _context.Vaccinations.Add(vaccination);
        await _context.SaveChangesAsync();

        return (ServiceResult<Vaccination>.Ok(vaccination), false);
    }

    public async Task<(ServiceResult<Vaccination> Result, bool Forbidden)> UpdateVaccinationAsync(
        Vaccination vaccination,
        string userId,
        bool isAdminOrVet)
    {
        var existing = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == vaccination.Id);

        if (existing is null)
        {
            return (ServiceResult<Vaccination>.Fail("Güncellenecek aşı kaydı bulunamadı."), false);
        }

        if (!isAdminOrVet && existing.Pet?.OwnerId != userId)
        {
            return (ServiceResult<Vaccination>.Fail("Bu aşı kaydını düzenleme yetkiniz yok."), true);
        }

        if (vaccination.NextDueDate.HasValue && vaccination.NextDueDate.Value < vaccination.AdministeredDate)
        {
            return (ServiceResult<Vaccination>.Fail("Bir sonraki doz tarihi, yapıldığı tarihten önce olamaz."), false);
        }

        existing.VaccineName = vaccination.VaccineName.Trim();
        existing.AdministeredDate = vaccination.AdministeredDate;
        existing.NextDueDate = vaccination.NextDueDate;
        existing.Notes = string.IsNullOrWhiteSpace(vaccination.Notes) ? null : vaccination.Notes.Trim();

        await _context.SaveChangesAsync();
        return (ServiceResult<Vaccination>.Ok(existing), false);
    }

    public async Task<(ServiceResult Result, bool Forbidden, int? PetId)> DeleteVaccinationAsync(
        int vaccinationId,
        string userId,
        bool isAdminOrVet)
    {
        var existing = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == vaccinationId);

        if (existing is null)
        {
            return (ServiceResult.Fail("Silinecek aşı kaydı bulunamadı."), false, null);
        }

        if (!isAdminOrVet && existing.Pet?.OwnerId != userId)
        {
            return (ServiceResult.Fail("Bu aşı kaydını silme yetkiniz yok."), true, null);
        }

        var petId = existing.PetId;
        _context.Vaccinations.Remove(existing);
        await _context.SaveChangesAsync();

        return (ServiceResult.Ok(), false, petId);
    }
}
