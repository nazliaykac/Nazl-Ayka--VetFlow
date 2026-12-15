using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetFlow.Data;
using VetFlow.Models.DTOs;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize(AuthenticationSchemes = Roles.CookieAndJwtSchemes)]
public class PetsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public PetsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Bir evcil hayvanın geçmiş ve yaklaşan aşılarını DTO olarak getirir (IDOR yetki kontrollü).
    /// </summary>
    [HttpGet("{id:int}/vaccinations")]
    [ProducesResponseType(typeof(PetVaccinationReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVaccinations(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdminOrVet = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veterinarian);

        var (report, forbidden) = await _reportService.GetPetVaccinationReportAsync(id, userId, isAdminOrVet);
        if (forbidden)
        {
            return Forbid();
        }

        if (report is null)
        {
            return NotFound(new { message = $"ID={id} olan evcil hayvan bulunamadı." });
        }

        return Ok(report);
    }
}
