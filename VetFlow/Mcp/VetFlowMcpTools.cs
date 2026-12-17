using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetFlow.Data;
using VetFlow.Services;
using VetFlow.Services.Interfaces;

namespace VetFlow.Mcp;

[McpServerToolType]
public class VetFlowMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IPetService _petService;
    private readonly IAppointmentService _appointmentService;
    private readonly IReportService _reportService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetFlowMcpTools(
        IServiceCatalogService serviceCatalog,
        IPetService petService,
        IAppointmentService appointmentService,
        IReportService reportService,
        IHttpContextAccessor httpContextAccessor)
    {
        _serviceCatalog = serviceCatalog;
        _petService = petService;
        _appointmentService = appointmentService;
        _reportService = reportService;
        _httpContextAccessor = httpContextAccessor;
    }

    private (string? UserId, bool IsAdmin) GetCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return (null, false);
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = user.IsInRole(Roles.Admin);
        return (userId, isAdmin);
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniklerde sunulan aktif veteriner hizmetlerini (hizmetId, klinik, süre ve ücret bilgileriyle) listeler.")]
    public async Task<string> ListServicesAsync(
        [Description("İsteğe bağlı klinik ID filtresi.")] int? klinikId = null)
    {
        var services = await _serviceCatalog.GetAllAsync(klinikId, onlyActive: true);
        var result = services
            .Where(s => s.Clinic != null && s.Clinic.IsActive)
            .Select(s => new
            {
                hizmetId = s.Id,
                hizmetAdi = s.Name,
                klinikId = s.ClinicId,
                klinikAdi = s.Clinic!.Name,
                sureDakika = s.DurationMinutes,
                ucretTl = s.Price
            })
            .ToList();

        return JsonSerializer.Serialize(new { hizmetler = result }, JsonOptions);
    }

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Oturum açmış kullanıcının kendi kayıtlı evcil hayvanlarını listeler.")]
    public async Task<string> ListMyPetsAsync()
    {
        var (userId, _) = GetCurrentUser();
        if (string.IsNullOrEmpty(userId))
        {
            return JsonSerializer.Serialize(new { basarili = false, hata = "Yetkilendirme gereklidir." }, JsonOptions);
        }

        var pets = await _petService.GetPetsForUserAsync(userId, isAdminOrVet: false);
        var result = pets.Select(p => new
        {
            hayvanId = p.Id,
            ad = p.Name,
            tur = p.Species,
            irk = p.Breed,
            dogumTarihi = p.BirthDate.ToString("yyyy-MM-dd"),
            kiloKg = p.WeightKg
        }).ToList();

        return JsonSerializer.Serialize(new { evcilHayvanlar = result }, JsonOptions);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih (yyyy-MM-dd) için o gün müsait olan veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> GetAvailableSlotsAsync(
        [Description("Hizmet ID (hizmetleri_listele aracı ile öğrenilebilir).")] int hizmetId,
        [Description("Randevu tarihi (yyyy-MM-dd formatında, örn: 2026-12-17).")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate)
            && !DateOnly.TryParse(tarih, out parsedDate))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında giriniz (örn: 2026-12-17)."
            }, JsonOptions);
        }

        var service = await _serviceCatalog.GetByIdAsync(hizmetId);
        if (service is null || !service.IsActive)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = $"ID={hizmetId} olan aktif bir hizmet bulunamadı."
            }, JsonOptions);
        }

        var slots = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            hizmet = service.Name,
            klinik = service.Clinic?.Name,
            sureDakika = service.DurationMinutes,
            ucretTl = service.Price,
            tarih = parsedDate.ToString("yyyy-MM-dd"),
            hekimler = slots.Select(s => new
            {
                veterinerId = s.VeterinarianId,
                hekim = $"{s.Title} {s.VeterinarianName}",
                uzmanlik = s.Specialties,
                uygunSaatler = s.AvailableTimes
            })
        }, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Oturum açmış kullanıcının belirttiği evcil hayvanının geçmiş aşı kayıtlarını ve yaklaşan aşı tarihlerini döndürür.")]
    public async Task<string> GetVaccinationScheduleAsync(
        [Description("Evcil hayvanın adı (örn: Pamuk).")] string hayvanAdi)
    {
        var (userId, _) = GetCurrentUser();
        if (string.IsNullOrEmpty(userId))
        {
            return JsonSerializer.Serialize(new { basarili = false, hata = "Yetkilendirme gereklidir." }, JsonOptions);
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return JsonSerializer.Serialize(new { basarili = false, hata = "Lütfen bir evcil hayvan adı belirtiniz." }, JsonOptions);
        }

        var pet = await _petService.FindPetByNameForUserAsync(userId, hayvanAdi);
        if (pet is null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = $"Hesabınızda '{hayvanAdi}' adında bir evcil hayvan bulunamadı."
            }, JsonOptions);
        }

        var (report, forbidden) = await _reportService.GetPetVaccinationReportAsync(pet.Id, userId, isAdminOrVet: false);
        if (forbidden || report is null)
        {
            return JsonSerializer.Serialize(new { basarili = false, hata = "Bu evcil hayvanın aşı bilgilerine erişim yetkiniz yok." }, JsonOptions);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            evcilHayvan = report.PetName,
            tur = report.Species,
            irk = report.Breed,
            yaklasanAsilar = report.UpcomingVaccinations,
            gecmisAsilar = report.PastVaccinations
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Oturum açmış kullanıcının evcil hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur; saat çakışması veya müsaitlik sorunu varsa nedenini açıklar.")]
    public async Task<string> CreateAppointmentAsync(
        [Description("Evcil hayvanın adı (örn: Pamuk).")] string hayvanAdi,
        [Description("Hizmet ID (hizmetleri_listele ile alınabilir).")] int hizmetId,
        [Description("Veteriner hekim ID (uygun_saatler ile alınabilir).")] int veterinerId,
        [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm formatında, örn: 2026-12-17 10:00).")] string tarihSaat,
        [Description("Hekime iletilecek isteğe bağlı not.")] string? not = null)
    {
        var (userId, isAdmin) = GetCurrentUser();
        if (string.IsNullOrEmpty(userId))
        {
            return JsonSerializer.Serialize(new { basarili = false, hata = "Yetkilendirme gereklidir." }, JsonOptions);
        }

        if (!DateTime.TryParseExact(
                tarihSaat.Trim(),
                ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var startTime)
            && !DateTime.TryParse(tarihSaat, out startTime))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = "Geçersiz tarih/saat formatı. Örnek format: 2026-12-17 10:00"
            }, JsonOptions);
        }

        var pet = await _petService.FindPetByNameForUserAsync(userId, hayvanAdi);
        if (pet is null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = $"Hesabınızda '{hayvanAdi}' adında bir evcil hayvan bulunamadı."
            }, JsonOptions);
        }

        var (result, forbidden) = await _appointmentService.CreateAppointmentAsync(
            userId,
            isAdmin,
            pet.Id,
            hizmetId,
            veterinerId,
            startTime,
            not);

        if (forbidden)
        {
            return JsonSerializer.Serialize(new { basarili = false, hata = "Bu işlem için yetkiniz bulunmamaktadır." }, JsonOptions);
        }

        if (!result.Succeeded || result.Data is null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = result.ErrorMessage ?? "Randevu oluşturulamadı."
            }, JsonOptions);
        }

        var created = result.Data;
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu.",
            randevu = new
            {
                randevuId = created.Id,
                evcilHayvan = pet.Name,
                baslangic = created.StartTime.ToString("yyyy-MM-dd HH:mm"),
                bitis = created.EndTime.ToString("yyyy-MM-dd HH:mm"),
                sureDakika = created.DurationMinutes,
                ucretTl = created.Price,
                durum = AppointmentStatusHelper.ToTurkishLabel(created.Status)
            }
        }, JsonOptions);
    }
}
