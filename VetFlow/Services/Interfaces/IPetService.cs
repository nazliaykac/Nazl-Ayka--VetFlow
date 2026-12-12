using VetFlow.Models.Entities;

namespace VetFlow.Services.Interfaces;

public interface IPetService
{
    Task<List<Pet>> GetPetsForUserAsync(string userId, bool isAdminOrVet, string? search = null);
    Task<(Pet? Pet, bool Forbidden)> GetPetByIdAsync(int petId, string userId, bool isAdminOrVet);
    Task<Pet?> FindPetByNameForUserAsync(string userId, string petName);

    Task<ServiceResult<Pet>> CreatePetAsync(Pet pet, string ownerId);
    Task<(ServiceResult<Pet> Result, bool Forbidden)> UpdatePetAsync(Pet pet, string userId, bool isAdmin);
    Task<(ServiceResult Result, bool Forbidden, string? DeletedPhotoPath)> DeletePetAsync(int petId, string userId, bool isAdmin);

    Task<List<Vaccination>> GetVaccinationsForUserAsync(string userId, bool isAdminOrVet, int? petId = null);
    Task<(Vaccination? Vaccination, bool Forbidden)> GetVaccinationByIdAsync(int vaccinationId, string userId, bool isAdminOrVet);
    Task<(ServiceResult<Vaccination> Result, bool Forbidden)> AddVaccinationAsync(Vaccination vaccination, string userId, bool isAdminOrVet);
    Task<(ServiceResult<Vaccination> Result, bool Forbidden)> UpdateVaccinationAsync(Vaccination vaccination, string userId, bool isAdminOrVet);
    Task<(ServiceResult Result, bool Forbidden, int? PetId)> DeleteVaccinationAsync(int vaccinationId, string userId, bool isAdminOrVet);
}
