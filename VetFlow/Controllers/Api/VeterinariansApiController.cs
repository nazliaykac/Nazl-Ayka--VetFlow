using Microsoft.AspNetCore.Mvc;
using VetFlow.Models.DTOs;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly IAppointmentService _appointmentService;
    private readonly IServiceCatalogService _serviceCatalog;

    public VeterinariansApiController(
        IReportService reportService,
        IAppointmentService appointmentService,
        IServiceCatalogService serviceCatalog)
    {
        _reportService = reportService;
        _appointmentService = appointmentService;
        _serviceCatalog = serviceCatalog;
    }

    /// <summary>
    /// Tüm aktif veteriner hekimleri opsiyonel klinik, uzmanlık veya hizmet filtresiyle (LINQ) listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinarianSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? clinicId,
        [FromQuery] string? specialty,
        [FromQuery] int? serviceId)
    {
        var vets = await _reportService.GetVeterinariansReportAsync(clinicId, specialty, serviceId);
        return Ok(vets);
    }

    /// <summary>
    /// Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saat dilimlerini getirir.
    /// </summary>
    [HttpGet("available")]
    [ProducesResponseType(typeof(List<VeterinarianAvailableSlotsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailable(
        [FromQuery] int serviceId,
        [FromQuery] string? date)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { message = "Geçerli bir serviceId parametresi gereklidir." });
        }

        if (string.IsNullOrWhiteSpace(date) || !DateOnly.TryParse(date, out var parsedDate))
        {
            return BadRequest(new { message = "Geçerli bir tarih parametresi gereklidir (örn: 2026-12-16)." });
        }

        var service = await _serviceCatalog.GetByIdAsync(serviceId);
        if (service is null || !service.IsActive)
        {
            return NotFound(new { message = $"ID={serviceId} olan aktif bir hizmet bulunamadı." });
        }

        var available = await _appointmentService.GetAvailableSlotsAsync(serviceId, parsedDate);
        return Ok(available);
    }
}
