using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetFlow.Data;
using VetFlow.Models.DTOs;
using VetFlow.Models.Entities;
using VetFlow.Services;
using VetFlow.Services.Interfaces;

namespace VetFlow.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize(AuthenticationSchemes = Roles.CookieAndJwtSchemes)]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IVeterinarianService _veterinarianService;

    public AppointmentsApiController(
        IAppointmentService appointmentService,
        IVeterinarianService veterinarianService)
    {
        _appointmentService = appointmentService;
        _veterinarianService = veterinarianService;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = User.IsInRole(Roles.Admin);
        int? vetId = null;

        if (User.IsInRole(Roles.Veterinarian) && !isAdmin)
        {
            vetId = (await _veterinarianService.GetByUserIdAsync(userId))?.Id;
        }

        var (appointment, forbidden) = await _appointmentService.GetByIdAsync(id, userId, isAdmin, vetId);
        if (forbidden)
        {
            return Forbid();
        }

        if (appointment is null)
        {
            return NotFound(new { message = $"ID={id} olan randevu bulunamadı." });
        }

        return Ok(MapToDto(appointment));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentApiRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = User.IsInRole(Roles.Admin);

        var (result, forbidden) = await _appointmentService.CreateAppointmentAsync(
            userId,
            isAdmin,
            request.PetId,
            request.ServiceId,
            request.VeterinarianId,
            request.StartTime,
            request.OwnerNotes);

        if (forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded || result.Data is null)
        {
            return BadRequest(new { message = result.ErrorMessage ?? "Randevu oluşturulamadı." });
        }

        var (created, _) = await _appointmentService.GetByIdAsync(result.Data.Id, userId, isAdmin);
        var dto = MapToDto(created ?? result.Data);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    private static AppointmentDto MapToDto(Appointment a) => new()
    {
        Id = a.Id,
        ClinicName = a.Clinic?.Name ?? string.Empty,
        PetId = a.PetId,
        PetName = a.Pet?.Name ?? string.Empty,
        ServiceId = a.ServiceId,
        ServiceName = a.Service?.Name ?? string.Empty,
        VeterinarianId = a.VeterinarianId,
        VeterinarianName = a.Veterinarian is null ? string.Empty : $"{a.Veterinarian.Title} {a.Veterinarian.User?.FullName}",
        StartTime = a.StartTime.ToString("yyyy-MM-dd HH:mm"),
        EndTime = a.EndTime.ToString("yyyy-MM-dd HH:mm"),
        DurationMinutes = a.DurationMinutes,
        Price = a.Price,
        Status = AppointmentStatusHelper.ToTurkishLabel(a.Status),
        OwnerNotes = a.OwnerNotes,
        ExaminationNote = a.ExaminationNote
    };
}
