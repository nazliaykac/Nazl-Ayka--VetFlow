using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models.Entities;
using VetFlow.Models.Enums;
using VetFlow.Models.ViewModels;

namespace VetFlow.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var members = await _userManager.GetUsersInRoleAsync(Roles.Member);

        var vm = new AdminDashboardViewModel
        {
            ClinicCount = await _context.Clinics.CountAsync(),
            ActiveClinicCount = await _context.Clinics.CountAsync(c => c.IsActive),
            ServiceCount = await _context.Services.CountAsync(),
            VeterinarianCount = await _context.Veterinarians.CountAsync(),
            MemberCount = members.Count,
            PetCount = await _context.Pets.CountAsync(),
            PendingAppointmentCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
            TotalAppointmentCount = await _context.Appointments.CountAsync()
        };

        return View(vm);
    }
}
