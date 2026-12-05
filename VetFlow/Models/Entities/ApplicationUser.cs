using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetFlow.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(128)]
    [Display(Name = "MCP API Anahtarı")]
    public string? McpApiKey { get; set; }

    [Display(Name = "Kayıt Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public Veterinarian? VeterinarianProfile { get; set; }
}
