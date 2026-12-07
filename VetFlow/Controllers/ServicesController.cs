using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Models.ViewModels;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ServicesController : Controller
{
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IClinicService _clinicService;

    public ServicesController(
        IServiceCatalogService serviceCatalog,
        IClinicService clinicService)
    {
        _serviceCatalog = serviceCatalog;
        _clinicService = clinicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? clinicId)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", clinicId);
        ViewBag.SelectedClinicId = clinicId;

        var services = await _serviceCatalog.GetAllAsync(clinicId);
        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        return View(service);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? clinicId)
    {
        var vm = new ServiceFormViewModel
        {
            ClinicId = clinicId ?? 0,
            Clinics = await BuildClinicSelectListAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync();
            return View(model);
        }

        var entity = new Service
        {
            ClinicId = model.ClinicId,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        };

        var result = await _serviceCatalog.CreateAsync(entity);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet oluşturulamadı.");
            model.Clinics = await BuildClinicSelectListAsync();
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{entity.Name}\" hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        var vm = new ServiceFormViewModel
        {
            Id = service.Id,
            ClinicId = service.ClinicId,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            IsActive = service.IsActive,
            Clinics = await BuildClinicSelectListAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync();
            return View(model);
        }

        var entity = new Service
        {
            Id = model.Id,
            ClinicId = model.ClinicId,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        };

        var result = await _serviceCatalog.UpdateAsync(entity);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet güncellenemedi.");
            model.Clinics = await BuildClinicSelectListAsync();
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{model.Name}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _serviceCatalog.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Hizmet başarıyla silindi.";
        return RedirectToAction(nameof(Index));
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
}
