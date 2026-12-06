using VetFlow.Models.Entities;

namespace VetFlow.Models.ViewModels;

public class HomeIndexViewModel
{
    public int ClinicCount { get; set; }
    public int VeterinarianCount { get; set; }
    public int ServiceCount { get; set; }
    public List<Clinic> Clinics { get; set; } = new();
}
