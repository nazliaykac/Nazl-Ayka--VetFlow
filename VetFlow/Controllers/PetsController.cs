using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Models.ViewModels;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize]
public class PetsController : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 5 * 1024 * 1024;

    private readonly IPetService _petService;
    private readonly IWebHostEnvironment _env;

    public PetsController(IPetService petService, IWebHostEnvironment env)
    {
        _petService = petService;
        _env = env;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(Roles.Admin);
    private bool IsAdminOrVet => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veterinarian);

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        ViewBag.Search = search;
        ViewBag.IsAdminOrVet = IsAdminOrVet;
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdminOrVet, search);
        return View(pets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var (pet, forbidden) = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdminOrVet);
        if (forbidden)
        {
            return Forbid();
        }

        if (pet is null)
        {
            return NotFound();
        }

        ViewBag.CanEditPet = IsAdmin || pet.OwnerId == CurrentUserId;
        return View(pet);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? photoPath = null;
        if (model.PhotoFile is not null && model.PhotoFile.Length > 0)
        {
            var (savedPath, photoError) = await SavePhotoAsync(model.PhotoFile);
            if (photoError is not null)
            {
                ModelState.AddModelError(nameof(model.PhotoFile), photoError);
                return View(model);
            }
            photoPath = savedPath;
        }

        var pet = new Pet
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoPath = photoPath
        };

        var result = await _petService.CreatePetAsync(pet, CurrentUserId);
        if (!result.Succeeded)
        {
            DeletePhotoIfLocal(photoPath);
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan kaydedilemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{pet.Name}\" başarıyla kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (pet, forbidden) = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (pet is null)
        {
            return NotFound();
        }

        var vm = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var (existing, checkForbidden) = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdmin);
        if (checkForbidden)
        {
            return Forbid();
        }

        if (existing is null)
        {
            return NotFound();
        }

        model.ExistingPhotoPath = existing.PhotoPath;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? finalPhotoPath = existing.PhotoPath;
        string? newPhotoPath = null;

        if (model.PhotoFile is not null && model.PhotoFile.Length > 0)
        {
            var (savedPath, photoError) = await SavePhotoAsync(model.PhotoFile);
            if (photoError is not null)
            {
                ModelState.AddModelError(nameof(model.PhotoFile), photoError);
                return View(model);
            }
            newPhotoPath = savedPath;
            finalPhotoPath = savedPath;
        }
        else if (model.RemovePhoto)
        {
            finalPhotoPath = null;
        }

        var updated = new Pet
        {
            Id = model.Id,
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoPath = finalPhotoPath
        };

        var (result, forbidden) = await _petService.UpdatePetAsync(updated, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            DeletePhotoIfLocal(newPhotoPath);
            return Forbid();
        }

        if (!result.Succeeded)
        {
            DeletePhotoIfLocal(newPhotoPath);
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan güncellenemedi.");
            return View(model);
        }

        if (existing.PhotoPath is not null && existing.PhotoPath != finalPhotoPath)
        {
            DeletePhotoIfLocal(existing.PhotoPath);
        }

        TempData["SuccessMessage"] = $"\"{model.Name}\" bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var (pet, forbidden) = await _petService.GetPetByIdAsync(id, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (pet is null)
        {
            return NotFound();
        }

        return View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (result, forbidden, deletedPhotoPath) = await _petService.DeletePetAsync(id, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        DeletePhotoIfLocal(deletedPhotoPath);
        TempData["SuccessMessage"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<(string? RelativePath, string? Error)> SavePhotoAsync(IFormFile file)
    {
        if (file.Length > MaxPhotoBytes)
        {
            return (null, "Fotoğraf boyutu en fazla 5 MB olabilir.");
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            return (null, "Yalnızca .jpg, .jpeg, .png veya .webp formatındaki fotoğraflar yüklenebilir.");
        }

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ($"/uploads/pets/{fileName}", null);
    }

    private void DeletePhotoIfLocal(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(relativePath);
        var fullPath = Path.Combine(_env.WebRootPath, "uploads", "pets", fileName);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
