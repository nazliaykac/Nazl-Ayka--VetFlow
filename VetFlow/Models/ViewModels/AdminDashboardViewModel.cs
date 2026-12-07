namespace VetFlow.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int ClinicCount { get; set; }
    public int ActiveClinicCount { get; set; }
    public int ServiceCount { get; set; }
    public int VeterinarianCount { get; set; }
    public int MemberCount { get; set; }
    public int PetCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public int TotalAppointmentCount { get; set; }
}
