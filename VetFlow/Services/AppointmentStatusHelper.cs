using VetFlow.Models.Enums;

namespace VetFlow.Services;

public static class AppointmentStatusHelper
{
    public static string ToTurkishLabel(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string ToBadgeClass(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "bg-warning-subtle text-warning-emphasis border border-warning-subtle",
        AppointmentStatus.Approved => "bg-success-subtle text-success border border-success-subtle",
        AppointmentStatus.Rejected => "bg-danger-subtle text-danger border border-danger-subtle",
        AppointmentStatus.Completed => "bg-primary-subtle text-primary border border-primary-subtle",
        AppointmentStatus.Cancelled => "bg-secondary-subtle text-secondary border",
        _ => "bg-light text-dark border"
    };
}
