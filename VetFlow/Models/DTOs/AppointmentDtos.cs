namespace VetFlow.Models.DTOs;

public class VeterinarianAvailableSlotsDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Specialties { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public string Date { get; set; } = string.Empty;
    public List<string> AvailableTimes { get; set; } = new();
}
