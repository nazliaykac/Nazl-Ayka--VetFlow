using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Models.ViewModels;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly IPetService _petService;

    public VaccinationsController(IPetService petService)
    {
        _petService = petService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdminOrVet => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veterinarian);

    [HttpGet]
    public async Task<IActionResult> Index(int? petId)
    {
        if (petId.HasValue)
        {
            var (_, forbidden) = await _petService.GetPetByIdAsync(petId.Value, CurrentUserId, IsAdminOrVet);
            if (forbidden)
            {
                return Forbid();
            }
        }

        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdminOrVet);
        ViewBag.Pets = new SelectList(pets, "Id", "Name", petId);
        ViewBag.SelectedPetId = petId;
        ViewBag.IsAdminOrVet = IsAdminOrVet;

        var vaccinations = await _petService.GetVaccinationsForUserAsync(CurrentUserId, IsAdminOrVet, petId);
        return View(vaccinations);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        if (petId.HasValue)
        {
            var (pet, forbidden) = await _petService.GetPetByIdAsync(petId.Value, CurrentUserId, IsAdminOrVet);
            if (forbidden)
            {
                return Forbid();
            }

            if (pet is null)
            {
                return NotFound();
            }
        }

        var vm = new VaccinationFormViewModel
        {
            PetId = petId ?? 0,
            Pets = await BuildPetSelectListAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Pets = await BuildPetSelectListAsync();
            return View(model);
        }

        var entity = new Vaccination
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        };

        var (result, forbidden) = await _petService.AddVaccinationAsync(entity, CurrentUserId, IsAdminOrVet);
        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı eklenemedi.");
            model.Pets = await BuildPetSelectListAsync();
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{model.VaccineName}\" aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = model.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (vaccination, forbidden) = await _petService.GetVaccinationByIdAsync(id, CurrentUserId, IsAdminOrVet);
        if (forbidden)
        {
            return Forbid();
        }

        if (vaccination is null)
        {
            return NotFound();
        }

        var vm = new VaccinationFormViewModel
        {
            Id = vaccination.Id,
            PetId = vaccination.PetId,
            PetName = vaccination.Pet?.Name,
            VaccineName = vaccination.VaccineName,
            AdministeredDate = vaccination.AdministeredDate,
            NextDueDate = vaccination.NextDueDate,
            Notes = vaccination.Notes
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = new Vaccination
        {
            Id = model.Id,
            PetId = model.PetId,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        };

        var (result, forbidden) = await _petService.UpdateVaccinationAsync(entity, CurrentUserId, IsAdminOrVet);
        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı güncellenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = result.Data!.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var (vaccination, forbidden) = await _petService.GetVaccinationByIdAsync(id, CurrentUserId, IsAdminOrVet);
        if (forbidden)
        {
            return Forbid();
        }

        if (vaccination is null)
        {
            return NotFound();
        }

        return View(vaccination);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (result, forbidden, petId) = await _petService.DeleteVaccinationAsync(id, CurrentUserId, IsAdminOrVet);
        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Aşı kaydı silindi.";
        return petId.HasValue
            ? RedirectToAction("Details", "Pets", new { id = petId.Value })
            : RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> BuildPetSelectListAsync()
    {
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdminOrVet);
        return pets.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = IsAdminOrVet && p.Owner is not null
                ? $"{p.Name} ({p.Species}) - {p.Owner.FullName}"
                : $"{p.Name} ({p.Species})"
        }).ToList();
    }
}
