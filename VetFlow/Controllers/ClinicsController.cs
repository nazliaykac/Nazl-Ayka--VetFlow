using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Models.ViewModels;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ClinicsController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        return View(clinics);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id, includeDetails: true);
        if (clinic is null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = new Clinic
        {
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone,
            Email = model.Email,
            OpenTime = model.OpenTime,
            CloseTime = model.CloseTime,
            IsActive = model.IsActive
        };

        var result = await _clinicService.CreateAsync(entity);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Klinik oluşturulamadı.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{entity.Name}\" kliniği başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        var vm = new ClinicFormViewModel
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Email = clinic.Email,
            OpenTime = clinic.OpenTime,
            CloseTime = clinic.CloseTime,
            IsActive = clinic.IsActive
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = new Clinic
        {
            Id = model.Id,
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone,
            Email = model.Email,
            OpenTime = model.OpenTime,
            CloseTime = model.CloseTime,
            IsActive = model.IsActive
        };

        var result = await _clinicService.UpdateAsync(entity);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Klinik güncellenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"\"{model.Name}\" kliniği güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id, includeDetails: true);
        if (clinic is null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _clinicService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Klinik başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }
}
