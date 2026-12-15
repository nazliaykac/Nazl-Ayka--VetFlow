using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetFlow.Data;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ReportsController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalog;

    public ReportsController(
        IClinicService clinicService,
        IServiceCatalogService serviceCatalog)
    {
        _clinicService = clinicService;
        _serviceCatalog = serviceCatalog;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        var services = await _serviceCatalog.GetAllAsync(onlyActive: true);

        ViewBag.Clinics = new SelectList(clinics, "Id", "Name");
        ViewBag.Services = new SelectList(services, "Id", "Name");
        return View();
    }
}
