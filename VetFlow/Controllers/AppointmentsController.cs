using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetFlow.Data;
using VetFlow.Models.Enums;
using VetFlow.Models.ViewModels;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IVeterinarianService _veterinarianService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IClinicService clinicService,
        IServiceCatalogService serviceCatalog,
        IVeterinarianService veterinarianService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _clinicService = clinicService;
        _serviceCatalog = serviceCatalog;
        _veterinarianService = veterinarianService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(Roles.Admin);
    private bool IsVet => User.IsInRole(Roles.Veterinarian);

    [HttpGet]
    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        int? vetId = null;
        if (IsVet && !IsAdmin)
        {
            var vetProfile = await _veterinarianService.GetByUserIdAsync(CurrentUserId);
            vetId = vetProfile?.Id;
        }

        ViewBag.SelectedStatus = status;
        ViewBag.IsAdmin = IsAdmin;
        ViewBag.IsVet = IsVet;
        ViewBag.CurrentVetId = vetId;

        var appointments = await _appointmentService.GetAppointmentsAsync(CurrentUserId, IsAdmin, vetId, status);
        return View(appointments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        int? currentVetId = null;
        if (IsVet && !IsAdmin)
        {
            var vetProfile = await _veterinarianService.GetByUserIdAsync(CurrentUserId);
            currentVetId = vetProfile?.Id;
        }

        var (appointment, forbidden) = await _appointmentService.GetByIdAsync(id, CurrentUserId, IsAdmin, currentVetId);
        if (forbidden)
        {
            return Forbid();
        }

        if (appointment is null)
        {
            return NotFound();
        }

        ViewBag.CanManageAsOwner = IsAdmin || appointment.Pet?.OwnerId == CurrentUserId;
        ViewBag.CanManageAsStaff = IsAdmin || (currentVetId.HasValue && appointment.VeterinarianId == currentVetId.Value);
        return View(appointment);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        var vm = new AppointmentFormViewModel
        {
            PetId = petId ?? 0,
            AppointmentDate = GetNextWeekday(DateOnly.FromDateTime(DateTime.Today.AddDays(1)))
        };

        await PopulateBookingOptionsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateBookingOptionsAsync(model);
            return View(model);
        }

        var startTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);

        var (result, forbidden) = await _appointmentService.CreateAppointmentAsync(
            CurrentUserId,
            IsAdmin,
            model.PetId,
            model.ServiceId,
            model.VeterinarianId,
            startTime,
            model.OwnerNotes);

        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            await PopulateBookingOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu. Onaylandığında durum güncellenecektir.";
        return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var (appointment, forbidden) = await _appointmentService.GetByIdAsync(id, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (appointment is null)
        {
            return NotFound();
        }

        if (!IsAdmin && appointment.Status != AppointmentStatus.Pending)
        {
            TempData["ErrorMessage"] = "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new AppointmentFormViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            ClinicId = appointment.ClinicId,
            ServiceId = appointment.ServiceId,
            VeterinarianId = appointment.VeterinarianId,
            AppointmentDate = DateOnly.FromDateTime(appointment.StartTime),
            AppointmentTime = TimeOnly.FromDateTime(appointment.StartTime),
            OwnerNotes = appointment.OwnerNotes
        };

        await PopulateBookingOptionsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateBookingOptionsAsync(model);
            return View(model);
        }

        var startTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);

        var (result, forbidden) = await _appointmentService.UpdateAppointmentAsync(
            model.Id,
            CurrentUserId,
            IsAdmin,
            model.PetId,
            model.ServiceId,
            model.VeterinarianId,
            startTime,
            model.OwnerNotes);

        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu güncellenemedi.");
            await PopulateBookingOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevu bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var (result, forbidden) = await _appointmentService.CancelAppointmentAsync(id, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
            TempData["SuccessMessage"] = "Randevu iptal edildi.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var (appointment, forbidden) = await _appointmentService.GetByIdAsync(id, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (appointment is null)
        {
            return NotFound();
        }

        return View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (result, forbidden) = await _appointmentService.DeleteAppointmentAsync(id, CurrentUserId, IsAdmin);
        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Randevu kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Veterinarian}")]
    public async Task<IActionResult> Approve(int id, string? returnUrl = null)
    {
        var currentVetId = await GetCurrentVetIdAsync();
        var (result, forbidden) = await _appointmentService.ApproveAppointmentAsync(id, IsAdmin, currentVetId);
        if (forbidden)
        {
            return Forbid();
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu onaylandı." : result.ErrorMessage;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Veterinarian}")]
    public async Task<IActionResult> Reject(int id, string? returnUrl = null)
    {
        var currentVetId = await GetCurrentVetIdAsync();
        var (result, forbidden) = await _appointmentService.RejectAppointmentAsync(id, IsAdmin, currentVetId);
        if (forbidden)
        {
            return Forbid();
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu reddedildi." : result.ErrorMessage;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Veterinarian}")]
    public async Task<IActionResult> Complete(int id, string examinationNote, string? returnUrl = null)
    {
        var currentVetId = await GetCurrentVetIdAsync();
        var (result, forbidden) = await _appointmentService.CompleteAppointmentAsync(id, IsAdmin, currentVetId, examinationNote);
        if (forbidden)
        {
            return Forbid();
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu tamamlandı ve muayene notu kaydedildi." : result.ErrorMessage;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<int?> GetCurrentVetIdAsync()
    {
        if (!IsVet)
        {
            return null;
        }

        var vet = await _veterinarianService.GetByUserIdAsync(CurrentUserId);
        return vet?.Id;
    }

    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int serviceId, DateOnly date, int? veterinarianId)
    {
        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date, veterinarianId);
        return Json(slots);
    }

    private async Task PopulateBookingOptionsAsync(AppointmentFormViewModel vm)
    {
        var pets = await _petService.GetPetsForUserAsync(CurrentUserId, IsAdmin);
        vm.Pets = pets.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = IsAdmin && p.Owner is not null
                ? $"{p.Name} ({p.Species}) - {p.Owner.FullName}"
                : $"{p.Name} ({p.Species})"
        }).ToList();

        var clinics = await _clinicService.GetAllAsync(onlyActive: true);
        vm.Clinics = clinics.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = $"{c.Name} ({c.OpenTime:HH:mm}-{c.CloseTime:HH:mm})"
        }).ToList();

        var services = await _serviceCatalog.GetAllAsync(onlyActive: true);
        vm.Services = services
            .Where(s => s.Clinic is not null && s.Clinic.IsActive)
            .Select(s => new BookingServiceOption
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic!.Name,
                Name = s.Name,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price
            }).ToList();

        var vets = await _veterinarianService.GetAllAsync(onlyActive: true);
        vm.Veterinarians = vets.Select(v => new BookingVetOption
        {
            Id = v.Id,
            ClinicId = v.ClinicId,
            DisplayName = $"{v.Title} {v.User?.FullName}",
            Specialties = v.Specialties,
            ServiceIds = v.VeterinarianServices.Select(vs => vs.ServiceId).ToList()
        }).ToList();

        if (vm.ClinicId == 0 && vm.ServiceId > 0)
        {
            vm.ClinicId = vm.Services.FirstOrDefault(s => s.Id == vm.ServiceId)?.ClinicId ?? 0;
        }
    }

    private static DateOnly GetNextWeekday(DateOnly date)
    {
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }
        return date;
    }
}
