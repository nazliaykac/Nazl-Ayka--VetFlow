using System.ComponentModel.DataAnnotations;

namespace VetFlow.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kullanıcı hesabı seçimi zorunludur.")]
    [Display(Name = "Kullanıcı Hesabı")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(60, ErrorMessage = "Unvan en fazla 60 karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(300, ErrorMessage = "Uzmanlık alanları en fazla 300 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Hakkında alanı en fazla 1000 karakter olabilir.")]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public ApplicationUser? User { get; set; }
    public Clinic? Clinic { get; set; }
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
