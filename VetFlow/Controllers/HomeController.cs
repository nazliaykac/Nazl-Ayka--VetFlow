using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models;
using VetFlow.Models.ViewModels;

namespace VetFlow.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var activeClinics = await _context.Clinics
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Include(c => c.Services.Where(s => s.IsActive))
            .Include(c => c.Veterinarians.Where(v => v.IsActive))
                .ThenInclude(v => v.User)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var vm = new HomeIndexViewModel
        {
            ClinicCount = activeClinics.Count,
            VeterinarianCount = await _context.Veterinarians.CountAsync(v => v.IsActive),
            ServiceCount = await _context.Services.CountAsync(s => s.IsActive),
            Clinics = activeClinics
        };

        return View(vm);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
