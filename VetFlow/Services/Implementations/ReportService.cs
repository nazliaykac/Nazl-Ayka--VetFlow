using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models.DTOs;
using VetFlow.Models.Enums;
using VetFlow.Services.Interfaces;

namespace VetFlow.Services.Implementations;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;
    private readonly IPetService _petService;

    public ReportService(ApplicationDbContext context, IPetService petService)
    {
        _context = context;
        _petService = petService;
    }

    public async Task<List<VeterinarianSummaryDto>> GetVeterinariansReportAsync(
        int? clinicId = null,
        string? specialty = null,
        int? serviceId = null)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .Where(v => v.IsActive && v.Clinic!.IsActive)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var term = specialty.Trim().ToLower();
            query = query.Where(v => v.Specialties.ToLower().Contains(term));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));
        }

        var vets = await query
            .OrderBy(v => v.Clinic!.Name)
            .ThenBy(v => v.User!.FullName)
            .ToListAsync();

        return vets.Select(v => new VeterinarianSummaryDto
        {
            Id = v.Id,
            Title = v.Title,
            FullName = v.User?.FullName ?? string.Empty,
            Specialties = v.Specialties,
            ClinicId = v.ClinicId,
            ClinicName = v.Clinic?.Name ?? string.Empty,
            Services = v.VeterinarianServices
                .Where(vs => vs.Service != null && vs.Service.IsActive)
                .OrderBy(vs => vs.Service!.Name)
                .Select(vs => vs.Service!.Name)
                .ToList(),
            WeeklyAvailability = v.Availabilities
                .OrderBy(a => DayOfWeekHelper.GetSortOrder(a.DayOfWeek))
                .ThenBy(a => a.StartTime)
                .Select(a => $"{DayOfWeekHelper.ToTurkishName(a.DayOfWeek)} {a.StartTime:HH:mm}-{a.EndTime:HH:mm}")
                .ToList()
        }).ToList();
    }

    public async Task<(PetVaccinationReportDto? Report, bool Forbidden)> GetPetVaccinationReportAsync(
        int petId,
        string currentUserId,
        bool isAdminOrVet)
    {
        var (pet, forbidden) = await _petService.GetPetByIdAsync(petId, currentUserId, isAdminOrVet);
        if (forbidden)
        {
            return (null, true);
        }

        if (pet is null)
        {
            return (null, false);
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        var past = pet.Vaccinations
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => new VaccinationItemDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate.ToString("yyyy-MM-dd"),
                NextDueDate = v.NextDueDate?.ToString("yyyy-MM-dd"),
                Status = v.NextDueDate is null
                    ? "Tek Doz"
                    : v.NextDueDate.Value < today
                        ? "Gecikmiş"
                        : v.NextDueDate.Value <= today.AddDays(30)
                            ? "Yaklaşıyor"
                            : "Planlandı",
                Notes = v.Notes
            })
            .ToList();

        var upcoming = pet.Vaccinations
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new VaccinationItemDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate.ToString("yyyy-MM-dd"),
                NextDueDate = v.NextDueDate!.Value.ToString("yyyy-MM-dd"),
                Status = v.NextDueDate.Value <= today.AddDays(30) ? "Yaklaşıyor" : "Planlandı",
                Notes = v.Notes
            })
            .ToList();

        return (new PetVaccinationReportDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            PastVaccinations = past,
            UpcomingVaccinations = upcoming
        }, false);
    }

    public async Task<ServiceRevenueReportDto> GetServiceRevenueReportAsync(
        int? clinicId = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Service)
            .Include(a => a.Clinic)
            .Where(a => a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected)
            .AsQueryable();

        string? clinicName = null;
        if (clinicId.HasValue)
        {
            query = query.Where(a => a.ClinicId == clinicId.Value);
            clinicName = await _context.Clinics
                .AsNoTracking()
                .Where(c => c.Id == clinicId.Value)
                .Select(c => c.Name)
                .FirstOrDefaultAsync();
        }

        if (startDate.HasValue)
        {
            var startDt = startDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= startDt);
        }

        if (endDate.HasValue)
        {
            var endExclusive = endDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < endExclusive);
        }

        var rows = await query
            .Select(a => new
            {
                a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : "Hizmet",
                ClinicName = a.Clinic != null ? a.Clinic.Name : "Klinik",
                a.Status,
                a.Price
            })
            .ToListAsync();

        var grouped = rows
            .GroupBy(r => new { r.ServiceId, r.ServiceName, r.ClinicName })
            .Select(g => new ServiceRevenueItemDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                ClinicName = g.Key.ClinicName,
                TotalAppointments = g.Count(),
                ApprovedOrCompletedCount = g.Count(x => x.Status is AppointmentStatus.Approved or AppointmentStatus.Completed),
                CompletedCount = g.Count(x => x.Status == AppointmentStatus.Completed),
                TotalRevenue = g.Sum(x => x.Price),
                CompletedRevenue = g.Where(x => x.Status == AppointmentStatus.Completed).Sum(x => x.Price)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ThenByDescending(x => x.TotalAppointments)
            .ToList();

        return new ServiceRevenueReportDto
        {
            ClinicFilter = clinicName,
            StartDate = startDate?.ToString("yyyy-MM-dd"),
            EndDate = endDate?.ToString("yyyy-MM-dd"),
            GrandTotalAppointments = grouped.Sum(x => x.TotalAppointments),
            GrandCompletedAppointments = grouped.Sum(x => x.CompletedCount),
            GrandTotalRevenue = grouped.Sum(x => x.TotalRevenue),
            GrandCompletedRevenue = grouped.Sum(x => x.CompletedRevenue),
            Services = grouped
        };
    }
}
