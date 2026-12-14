using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetFlow.Data;
using VetFlow.Models.Enums;
using VetFlow.Models.ViewModels;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize(Roles = Roles.Veterinarian)]
public class VetPanelController : Controller
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;

    public VetPanelController(
        IVeterinarianService veterinarianService,
        IAppointmentService appointmentService)
    {
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var vet = await _veterinarianService.GetByUserIdAsync(userId);
        if (vet is null)
        {
            TempData["ErrorMessage"] = "Hesabınıza tanımlı bir veteriner hekim profili bulunamadı. Lütfen yönetici ile iletişime geçiniz.";
            return RedirectToAction("Index", "Home");
        }

        var allAppointments = await _appointmentService.GetAppointmentsAsync(
            userId,
            isAdmin: false,
            veterinarianId: vet.Id);

        var vm = new VetPanelViewModel
        {
            Veterinarian = vet,
            PendingAppointments = allAppointments
                .Where(a => a.Status == AppointmentStatus.Pending)
                .OrderBy(a => a.StartTime)
                .ToList(),
            ApprovedAppointments = allAppointments
                .Where(a => a.Status == AppointmentStatus.Approved)
                .OrderBy(a => a.StartTime)
                .ToList(),
            CompletedAppointments = allAppointments
                .Where(a => a.Status == AppointmentStatus.Completed)
                .OrderByDescending(a => a.StartTime)
                .Take(10)
                .ToList()
        };

        return View(vm);
    }
}
