using VetFlow.Models.Entities;

namespace VetFlow.Models.ViewModels;

public class VetPanelViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public List<Appointment> PendingAppointments { get; set; } = new();
    public List<Appointment> ApprovedAppointments { get; set; } = new();
    public List<Appointment> CompletedAppointments { get; set; } = new();
}
