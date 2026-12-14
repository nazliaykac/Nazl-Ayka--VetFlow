using Microsoft.EntityFrameworkCore;
using VetFlow.Data;
using VetFlow.Models.DTOs;
using VetFlow.Models.Entities;
using VetFlow.Models.Enums;
using VetFlow.Services.Interfaces;

namespace VetFlow.Services.Implementations;

public class AppointmentService : IAppointmentService
{
    private const int SlotStepMinutes = 30;
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Appointment>> GetAppointmentsAsync(
        string currentUserId,
        bool isAdmin,
        int? veterinarianId = null,
        AppointmentStatus? status = null)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Service)
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.User)
            .AsQueryable();

        if (!isAdmin)
        {
            if (veterinarianId.HasValue)
            {
                query = query.Where(a => a.VeterinarianId == veterinarianId.Value);
            }
            else
            {
                query = query.Where(a => a.Pet!.OwnerId == currentUserId);
            }
        }
        else if (veterinarianId.HasValue)
        {
            query = query.Where(a => a.VeterinarianId == veterinarianId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        return await query
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<(Appointment? Appointment, bool Forbidden)> GetByIdAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin,
        int? currentVetId = null)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Service)
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.User)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return (null, false);
        }

        var isOwner = appointment.Pet?.OwnerId == currentUserId;
        var isAssignedVet = currentVetId.HasValue && appointment.VeterinarianId == currentVetId.Value;

        if (!isAdmin && !isOwner && !isAssignedVet)
        {
            return (null, true);
        }

        return (appointment, false);
    }

    public async Task<List<VeterinarianAvailableSlotsDto>> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        int? veterinarianId = null)
    {
        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive && s.Clinic!.IsActive);

        if (service is null || service.Clinic is null)
        {
            return new List<VeterinarianAvailableSlotsDto>();
        }

        var vetsQuery = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .Where(v =>
                v.IsActive &&
                v.ClinicId == service.ClinicId &&
                v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId));

        if (veterinarianId.HasValue)
        {
            vetsQuery = vetsQuery.Where(v => v.Id == veterinarianId.Value);
        }

        var vets = await vetsQuery
            .OrderBy(v => v.User!.FullName)
            .ToListAsync();

        if (!vets.Any())
        {
            return new List<VeterinarianAvailableSlotsDto>();
        }

        var vetIds = vets.Select(v => v.Id).ToList();
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var busyAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                vetIds.Contains(a.VeterinarianId) &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.Rejected &&
                a.StartTime < dayEnd &&
                a.EndTime > dayStart)
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        var results = new List<VeterinarianAvailableSlotsDto>();

        foreach (var vet in vets)
        {
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.DayOfWeek == date.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            var vetBusy = busyAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var availableTimes = new List<string>();

            foreach (var avail in dayAvailabilities)
            {
                var windowStart = avail.StartTime > service.Clinic.OpenTime
                    ? avail.StartTime
                    : service.Clinic.OpenTime;
                var windowEnd = avail.EndTime < service.Clinic.CloseTime
                    ? avail.EndTime
                    : service.Clinic.CloseTime;

                var cursor = date.ToDateTime(windowStart);
                var limitEnd = date.ToDateTime(windowEnd);

                while (cursor.AddMinutes(service.DurationMinutes) <= limitEnd)
                {
                    var slotEnd = cursor.AddMinutes(service.DurationMinutes);

                    var isFuture = cursor > now;
                    var hasConflict = vetBusy.Any(b => b.StartTime < slotEnd && cursor < b.EndTime);

                    if (isFuture && !hasConflict)
                    {
                        availableTimes.Add(cursor.ToString("HH:mm"));
                    }

                    cursor = cursor.AddMinutes(SlotStepMinutes);
                }
            }

            results.Add(new VeterinarianAvailableSlotsDto
            {
                VeterinarianId = vet.Id,
                VeterinarianName = vet.User?.FullName ?? "Veteriner Hekim",
                Title = vet.Title,
                Specialties = vet.Specialties,
                ClinicId = service.ClinicId,
                ClinicName = service.Clinic.Name,
                ServiceId = service.Id,
                ServiceName = service.Name,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                Date = date.ToString("yyyy-MM-dd"),
                AvailableTimes = availableTimes
            });
        }

        return results;
    }

    public async Task<(ServiceResult<Appointment> Result, bool Forbidden)> CreateAppointmentAsync(
        string currentUserId,
        bool isAdmin,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime startTime,
        string? ownerNotes)
    {
        var validation = await ValidateBookingRulesAsync(
            currentUserId,
            isAdmin,
            petId,
            serviceId,
            veterinarianId,
            startTime,
            excludeAppointmentId: null);

        if (validation.Forbidden)
        {
            return (ServiceResult<Appointment>.Fail(validation.Error!), true);
        }

        if (validation.Error is not null || validation.Service is null)
        {
            return (ServiceResult<Appointment>.Fail(validation.Error ?? "Randevu oluşturulamadı."), false);
        }

        var normalizedStart = new DateTime(
            startTime.Year,
            startTime.Month,
            startTime.Day,
            startTime.Hour,
            startTime.Minute,
            0);

        var appointment = new Appointment
        {
            ClinicId = validation.Service.ClinicId,
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            StartTime = normalizedStart,
            EndTime = normalizedStart.AddMinutes(validation.Service.DurationMinutes),
            DurationMinutes = validation.Service.DurationMinutes,
            Price = validation.Service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = string.IsNullOrWhiteSpace(ownerNotes) ? null : ownerNotes.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return (ServiceResult<Appointment>.Ok(appointment), false);
    }

    public async Task<(ServiceResult<Appointment> Result, bool Forbidden)> UpdateAppointmentAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime startTime,
        string? ownerNotes)
    {
        var existing = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (existing is null)
        {
            return (ServiceResult<Appointment>.Fail("Güncellenecek randevu bulunamadı."), false);
        }

        if (!isAdmin && existing.Pet?.OwnerId != currentUserId)
        {
            return (ServiceResult<Appointment>.Fail("Bu randevuyu düzenleme yetkiniz yok."), true);
        }

        if (!isAdmin && existing.Status != AppointmentStatus.Pending)
        {
            return (ServiceResult<Appointment>.Fail("Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir."), false);
        }

        var validation = await ValidateBookingRulesAsync(
            currentUserId,
            isAdmin,
            petId,
            serviceId,
            veterinarianId,
            startTime,
            excludeAppointmentId: appointmentId);

        if (validation.Forbidden)
        {
            return (ServiceResult<Appointment>.Fail(validation.Error!), true);
        }

        if (validation.Error is not null || validation.Service is null)
        {
            return (ServiceResult<Appointment>.Fail(validation.Error ?? "Randevu güncellenemedi."), false);
        }

        var normalizedStart = new DateTime(
            startTime.Year,
            startTime.Month,
            startTime.Day,
            startTime.Hour,
            startTime.Minute,
            0);

        existing.ClinicId = validation.Service.ClinicId;
        existing.PetId = petId;
        existing.VeterinarianId = veterinarianId;
        existing.ServiceId = serviceId;
        existing.StartTime = normalizedStart;
        existing.EndTime = normalizedStart.AddMinutes(validation.Service.DurationMinutes);
        existing.DurationMinutes = validation.Service.DurationMinutes;
        existing.Price = validation.Service.Price;
        existing.OwnerNotes = string.IsNullOrWhiteSpace(ownerNotes) ? null : ownerNotes.Trim();

        await _context.SaveChangesAsync();
        return (ServiceResult<Appointment>.Ok(existing), false);
    }

    public async Task<(ServiceResult Result, bool Forbidden)> CancelAppointmentAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin)
    {
        var existing = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (existing is null)
        {
            return (ServiceResult.Fail("İptal edilecek randevu bulunamadı."), false);
        }

        if (!isAdmin && existing.Pet?.OwnerId != currentUserId)
        {
            return (ServiceResult.Fail("Bu randevuyu iptal etme yetkiniz yok."), true);
        }

        if (existing.Status == AppointmentStatus.Completed)
        {
            return (ServiceResult.Fail("Tamamlanmış bir randevu iptal edilemez."), false);
        }

        if (existing.Status == AppointmentStatus.Cancelled)
        {
            return (ServiceResult.Fail("Bu randevu zaten iptal edilmiş."), false);
        }

        existing.Status = AppointmentStatus.Cancelled;
        await _context.SaveChangesAsync();

        return (ServiceResult.Ok(), false);
    }

    public async Task<(ServiceResult Result, bool Forbidden)> DeleteAppointmentAsync(
        int appointmentId,
        string currentUserId,
        bool isAdmin)
    {
        var existing = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (existing is null)
        {
            return (ServiceResult.Fail("Silinecek randevu bulunamadı."), false);
        }

        if (!isAdmin && existing.Pet?.OwnerId != currentUserId)
        {
            return (ServiceResult.Fail("Bu randevuyu silme yetkiniz yok."), true);
        }

        if (!isAdmin && existing.Status is AppointmentStatus.Approved or AppointmentStatus.Completed)
        {
            return (ServiceResult.Fail("Onaylanmış veya tamamlanmış randevular silinemez; önce iptal edebilirsiniz."), false);
        }

        _context.Appointments.Remove(existing);
        await _context.SaveChangesAsync();

        return (ServiceResult.Ok(), false);
    }

    public async Task<(ServiceResult Result, bool Forbidden)> ApproveAppointmentAsync(
        int appointmentId,
        bool isAdmin,
        int? currentVetId)
    {
        var existing = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (existing is null)
        {
            return (ServiceResult.Fail("Onaylanacak randevu bulunamadı."), false);
        }

        if (!isAdmin && (!currentVetId.HasValue || existing.VeterinarianId != currentVetId.Value))
        {
            return (ServiceResult.Fail("Yalnızca kendi randevularınızı onaylayabilirsiniz."), true);
        }

        if (existing.Status != AppointmentStatus.Pending)
        {
            return (ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir."), false);
        }

        existing.Status = AppointmentStatus.Approved;
        await _context.SaveChangesAsync();
        return (ServiceResult.Ok(), false);
    }

    public async Task<(ServiceResult Result, bool Forbidden)> RejectAppointmentAsync(
        int appointmentId,
        bool isAdmin,
        int? currentVetId)
    {
        var existing = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (existing is null)
        {
            return (ServiceResult.Fail("Reddedilecek randevu bulunamadı."), false);
        }

        if (!isAdmin && (!currentVetId.HasValue || existing.VeterinarianId != currentVetId.Value))
        {
            return (ServiceResult.Fail("Yalnızca kendi randevularınızı reddedebilirsiniz."), true);
        }

        if (existing.Status != AppointmentStatus.Pending)
        {
            return (ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular reddedilebilir."), false);
        }

        existing.Status = AppointmentStatus.Rejected;
        await _context.SaveChangesAsync();
        return (ServiceResult.Ok(), false);
    }

    public async Task<(ServiceResult Result, bool Forbidden)> CompleteAppointmentAsync(
        int appointmentId,
        bool isAdmin,
        int? currentVetId,
        string examinationNote)
    {
        var existing = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (existing is null)
        {
            return (ServiceResult.Fail("Tamamlanacak randevu bulunamadı."), false);
        }

        if (!isAdmin && (!currentVetId.HasValue || existing.VeterinarianId != currentVetId.Value))
        {
            return (ServiceResult.Fail("Yalnızca kendi randevularınıza muayene notu girebilirsiniz."), true);
        }

        if (existing.Status is not (AppointmentStatus.Approved or AppointmentStatus.Completed))
        {
            return (ServiceResult.Fail("Muayene notu girmek için randevunun önce onaylanmış olması gerekir."), false);
        }

        var trimmedNote = examinationNote?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedNote))
        {
            return (ServiceResult.Fail("Muayene notu boş bırakılamaz."), false);
        }

        if (trimmedNote.Length > 2000)
        {
            return (ServiceResult.Fail("Muayene notu en fazla 2000 karakter olabilir."), false);
        }

        existing.ExaminationNote = trimmedNote;
        existing.Status = AppointmentStatus.Completed;
        await _context.SaveChangesAsync();
        return (ServiceResult.Ok(), false);
    }

    private async Task<(Service? Service, string? Error, bool Forbidden)> ValidateBookingRulesAsync(
        string currentUserId,
        bool isAdmin,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime startTime,
        int? excludeAppointmentId)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
        {
            return (null, "Seçilen evcil hayvan bulunamadı.", false);
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return (null, "Başka bir üyeye ait evcil hayvan için randevu oluşturamazsınız.", true);
        }

        if (startTime <= DateTime.Now)
        {
            return (null, "Geçmiş bir tarih veya saate randevu alınamaz.", false);
        }

        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service is null || !service.IsActive)
        {
            return (null, "Seçilen hizmet bulunamadı veya şu an pasif durumda.", false);
        }

        if (service.Clinic is null || !service.Clinic.IsActive)
        {
            return (null, "Hizmetin bağlı olduğu klinik şu an aktif değil.", false);
        }

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null || !vet.IsActive)
        {
            return (null, "Seçilen veteriner hekim bulunamadı veya aktif değil.", false);
        }

        if (vet.ClinicId != service.ClinicId)
        {
            return (null, "Seçilen veteriner hekim bu hizmetin sunulduğu klinikte görev yapmamaktadır.", false);
        }

        if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
        {
            return (null, $"{vet.Title} {vet.User?.FullName} seçilen \"{service.Name}\" hizmetini vermemektedir.", false);
        }

        var endTime = startTime.AddMinutes(service.DurationMinutes);
        if (endTime.Date != startTime.Date)
        {
            return (null, "Randevu bitiş saati gün sınırını aşamaz.", false);
        }

        var startTod = TimeOnly.FromDateTime(startTime);
        var endTod = TimeOnly.FromDateTime(endTime);

        if (startTod < service.Clinic.OpenTime || endTod > service.Clinic.CloseTime)
        {
            return (null,
                $"Randevu saati ({startTod:HH:mm} - {endTod:HH:mm}, {service.DurationMinutes} dk) kliniğin çalışma saatleri ({service.Clinic.OpenTime:HH:mm} - {service.Clinic.CloseTime:HH:mm}) dışında kalıyor.",
                false);
        }

        var dayAvailabilities = vet.Availabilities
            .Where(a => a.DayOfWeek == startTime.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToList();

        var fitsAvailability = dayAvailabilities.Any(a => startTod >= a.StartTime && endTod <= a.EndTime);
        if (!fitsAvailability)
        {
            var dayName = DayOfWeekHelper.ToTurkishName(startTime.DayOfWeek);
            var availableSummary = dayAvailabilities.Any()
                ? string.Join(", ", dayAvailabilities.Select(a => $"{a.StartTime:HH:mm}-{a.EndTime:HH:mm}"))
                : "çalışma saati tanımlı değil";

            return (null,
                $"{vet.Title} {vet.User?.FullName} {dayName} günü {startTod:HH:mm} - {endTod:HH:mm} ({service.DurationMinutes} dk) aralığında müsait değil. Müsait saatler: {availableSummary}.",
                false);
        }

        var vetConflict = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == veterinarianId &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.Rejected &&
                (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value) &&
                a.StartTime < endTime &&
                startTime < a.EndTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();

        if (vetConflict is not null)
        {
            return (null,
                $"Çakışma tespit edildi: {vet.Title} {vet.User?.FullName} hekiminin {vetConflict.StartTime:HH:mm} - {vetConflict.EndTime:HH:mm} arasında başka bir randevusu bulunuyor ({service.Name} süresi: {service.DurationMinutes} dk).",
                false);
        }

        var petConflict = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.PetId == petId &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.Rejected &&
                (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value) &&
                a.StartTime < endTime &&
                startTime < a.EndTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();

        if (petConflict is not null)
        {
            return (null,
                $"{pet.Name} için {petConflict.StartTime:HH:mm} - {petConflict.EndTime:HH:mm} saatleri arasında zaten başka bir randevu bulunuyor.",
                false);
        }

        return (service, null, false);
    }
}
