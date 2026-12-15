using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetFlow.Data;
using VetFlow.Models.DTOs;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(
    AuthenticationSchemes = Roles.CookieAndJwtSchemes,
    Roles = Roles.Admin)]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro raporunu (LINQ GroupBy) DTO olarak döndürür.
    /// </summary>
    [HttpGet("revenue")]
    [ProducesResponseType(typeof(ServiceRevenueReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRevenue(
        [FromQuery] int? clinicId,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate)
    {
        DateOnly? parsedStart = null;
        DateOnly? parsedEnd = null;

        if (!string.IsNullOrWhiteSpace(startDate))
        {
            if (!DateOnly.TryParse(startDate, out var s))
            {
                return BadRequest(new { message = "Geçersiz startDate formatı (yyyy-MM-dd kullanınız)." });
            }
            parsedStart = s;
        }

        if (!string.IsNullOrWhiteSpace(endDate))
        {
            if (!DateOnly.TryParse(endDate, out var e))
            {
                return BadRequest(new { message = "Geçersiz endDate formatı (yyyy-MM-dd kullanınız)." });
            }
            parsedEnd = e;
        }

        if (parsedStart.HasValue && parsedEnd.HasValue && parsedEnd.Value < parsedStart.Value)
        {
            return BadRequest(new { message = "Bitiş tarihi başlangıç tarihinden önce olamaz." });
        }

        var report = await _reportService.GetServiceRevenueReportAsync(clinicId, parsedStart, parsedEnd);
        return Ok(report);
    }
}
