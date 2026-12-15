using System.ComponentModel.DataAnnotations;

namespace VetFlow.Models.DTOs;

public class LoginApiRequestDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Password { get; set; } = string.Empty;
}

public class JwtTokenResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class VeterinarianSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Specialties { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public List<string> Services { get; set; } = new();
    public List<string> WeeklyAvailability { get; set; } = new();
}

public class VaccinationItemDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public string AdministeredDate { get; set; } = string.Empty;
    public string? NextDueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class PetVaccinationReportDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public List<VaccinationItemDto> PastVaccinations { get; set; } = new();
    public List<VaccinationItemDto> UpcomingVaccinations { get; set; } = new();
}

public class CreateAppointmentApiRequestDto
{
    [Required]
    public int PetId { get; set; }

    [Required]
    public int ServiceId { get; set; }

    [Required]
    public int VeterinarianId { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [StringLength(500)]
    public string? OwnerNotes { get; set; }
}

public class AppointmentDto
{
    public int Id { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? OwnerNotes { get; set; }
    public string? ExaminationNote { get; set; }
}

public class ServiceRevenueItemDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int ApprovedOrCompletedCount { get; set; }
    public int CompletedCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal CompletedRevenue { get; set; }
}

public class ServiceRevenueReportDto
{
    public string? ClinicFilter { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public int GrandTotalAppointments { get; set; }
    public int GrandCompletedAppointments { get; set; }
    public decimal GrandTotalRevenue { get; set; }
    public decimal GrandCompletedRevenue { get; set; }
    public List<ServiceRevenueItemDto> Services { get; set; } = new();
}
