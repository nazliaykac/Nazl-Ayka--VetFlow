using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetFlow.Models.Entities;

namespace VetFlow.Models.ViewModels;

public class ServiceOptionViewModel
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
}

public class VeterinarianCreateViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta (Giriş Hesabı)")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Geçici şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25)]
    [Display(Name = "Telefon (İsteğe Bağlı)")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Bağlı Olduğu Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(60)]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public List<int> SelectedServiceIds { get; set; } = new();
    public List<SelectListItem> Clinics { get; set; } = new();
    public List<ServiceOptionViewModel> AvailableServices { get; set; } = new();
}

public class VeterinarianEditViewModel
{
    public int Id { get; set; }

    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25)]
    [Display(Name = "Telefon (İsteğe Bağlı)")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Bağlı Olduğu Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(60)]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public List<int> SelectedServiceIds { get; set; } = new();
    public List<SelectListItem> Clinics { get; set; } = new();
    public List<ServiceOptionViewModel> AvailableServices { get; set; } = new();
}

public class VetAvailabilityFormViewModel
{
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);
}

public class VeterinarianDetailsViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public VetAvailabilityFormViewModel NewAvailability { get; set; } = new();
}
