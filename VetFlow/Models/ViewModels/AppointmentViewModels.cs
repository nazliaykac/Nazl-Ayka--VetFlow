using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetFlow.Models.ViewModels;

public class BookingServiceOption
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
}

public class BookingVetOption
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Specialties { get; set; } = string.Empty;
    public List<int> ServiceIds { get; set; } = new();
}

public class AppointmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [Display(Name = "Randevu Saati")]
    public TimeOnly AppointmentTime { get; set; } = new(10, 0);

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Hekime Not (İsteğe Bağlı)")]
    public string? OwnerNotes { get; set; }

    public List<SelectListItem> Pets { get; set; } = new();
    public List<SelectListItem> Clinics { get; set; } = new();
    public List<BookingServiceOption> Services { get; set; } = new();
    public List<BookingVetOption> Veterinarians { get; set; } = new();
}
