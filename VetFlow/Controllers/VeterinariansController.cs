using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetFlow.Data;
using VetFlow.Models.ViewModels;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize(Roles = Roles.Admin)]
public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalog;

    public VeterinariansController(
        IVeterinarianService veterinarianService,
        IClinicService clinicService,
        IServiceCatalogService serviceCatalog)
    {
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
        _serviceCatalog = serviceCatalog;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? clinicId)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", clinicId);

        var vets = await _veterinarianService.GetAllAsync(clinicId);
        return View(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var vm = new VeterinarianDetailsViewModel
        {
            Veterinarian = vet,
            NewAvailability = new VetAvailabilityFormViewModel
            {
                VeterinarianId = vet.Id,
                StartTime = vet.Clinic?.OpenTime ?? new TimeOnly(9, 0),
                EndTime = vet.Clinic?.CloseTime ?? new TimeOnly(17, 0)
            }
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? clinicId)
    {
        var vm = new VeterinarianCreateViewModel
        {
            ClinicId = clinicId ?? 0,
            Clinics = await BuildClinicSelectListAsync(),
            AvailableServices = await BuildServiceOptionsAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync();
            model.AvailableServices = await BuildServiceOptionsAsync();
            return View(model);
        }

        var result = await _veterinarianService.CreateAsync(
            model.FullName,
            model.Email,
            model.Password,
            model.PhoneNumber,
            model.ClinicId,
            model.Title,
            model.Specialties,
            model.Bio,
            model.IsActive,
            model.SelectedServiceIds);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner hekim oluşturulamadı.");
            model.Clinics = await BuildClinicSelectListAsync();
            model.AvailableServices = await BuildServiceOptionsAsync();
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{model.Title} {model.FullName}\" başarıyla eklendi. Şimdi haftalık müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var vm = new VeterinarianEditViewModel
        {
            Id = vet.Id,
            Email = vet.User?.Email ?? string.Empty,
            FullName = vet.User?.FullName ?? string.Empty,
            PhoneNumber = vet.User?.PhoneNumber,
            ClinicId = vet.ClinicId,
            Title = vet.Title,
            Specialties = vet.Specialties,
            Bio = vet.Bio,
            IsActive = vet.IsActive,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList(),
            Clinics = await BuildClinicSelectListAsync(),
            AvailableServices = await BuildServiceOptionsAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync();
            model.AvailableServices = await BuildServiceOptionsAsync();
            return View(model);
        }

        var result = await _veterinarianService.UpdateAsync(
            model.Id,
            model.FullName,
            model.PhoneNumber,
            model.ClinicId,
            model.Title,
            model.Specialties,
            model.Bio,
            model.IsActive,
            model.SelectedServiceIds);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner hekim güncellenemedi.");
            model.Clinics = await BuildClinicSelectListAsync();
            model.AvailableServices = await BuildServiceOptionsAsync();
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{model.Title} {model.FullName}\" bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        return View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _veterinarianService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Veteriner hekim kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(VetAvailabilityFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Lütfen geçerli gün ve saat aralığı giriniz.";
            return RedirectToAction(nameof(Details), new { id = model.VeterinarianId });
        }

        var result = await _veterinarianService.AddAvailabilityAsync(
            model.VeterinarianId,
            model.DayOfWeek,
            model.StartTime,
            model.EndTime);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
            TempData["SuccessMessage"] = "Haftalık müsaitlik aralığı eklendi.";
        }

        return RedirectToAction(nameof(Details), new { id = model.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int veterinarianId, int availabilityId)
    {
        var result = await _veterinarianService.DeleteAvailabilityAsync(veterinarianId, availabilityId);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
            TempData["SuccessMessage"] = "Müsaitlik aralığı silindi.";
        }

        return RedirectToAction(nameof(Details), new { id = veterinarianId });
    }

    private async Task<List<SelectListItem>> BuildClinicSelectListAsync()
    {
        var clinics = await _clinicService.GetAllAsync();
        return clinics.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.IsActive ? c.Name : $"{c.Name} (Pasif)"
        }).ToList();
    }

    private async Task<List<ServiceOptionViewModel>> BuildServiceOptionsAsync()
    {
        var services = await _serviceCatalog.GetAllAsync();
        return services.Select(s => new ServiceOptionViewModel
        {
            Id = s.Id,
            ClinicId = s.ClinicId,
            ClinicName = s.Clinic?.Name ?? string.Empty,
            Name = s.Name,
            DurationMinutes = s.DurationMinutes,
            Price = s.Price
        }).ToList();
    }
}
