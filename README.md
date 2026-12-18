# VetFlow — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** VetFlow — Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** B241200049 — Nazlı Aykaç
- **Ders Grubu:** A
- **GitHub Bağlantısı:** https://github.com/nazliaykac/Nazl-Ayka--VetFlow

---

## 1. Proje Tanıtımı

**VetFlow**, Sakarya Üniversitesi 2026–2027 Güz Dönemi **Web Programlama** dersi proje ödevi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen çoklu klinik destekli bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama; veteriner kliniklerinin çalışma saatlerini ve sundukları hizmetleri, veteriner hekimlerin uzmanlık alanları ile haftalık müsaitlik takvimlerini, hayvan sahiplerinin evcil hayvan profillerini (isteğe bağlı fotoğraf yüklemeli), aşı geçmişi ve yaklaşan aşı tarihlerini, hekim muayene notlarını ve hizmet süresi dahil çakışma kontrollü randevu süreçlerini tek bir platformda yönetir.

Sistemde tüm iş kuralları (`Services/` katmanı) **tek merkezde** yazılmıştır; **MVC sayfaları**, **REST API uçları** ve resmi `ModelContextProtocol.AspNetCore` paketiyle sunulan **MCP (Model Context Protocol) sunucusu** aynı servis katmanını ortak olarak kullanır.

---

## 2. Kullanılan Teknolojiler ve Mimari

- **Framework & Dil:** ASP.NET Core MVC (`.NET 10 LTS`, `global.json` ile `10.0.404` sabitli), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core (`Code First`, `Migration`), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Cookie) + JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- **Yapay Zekâ / MCP Sunucusu:** `ModelContextProtocol.AspNetCore` (`2.4.1`) — Streamable HTTP (`/mcp`)
- **Arayüz & Doğrulama:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery + jQuery Unobtrusive Validation (hem istemci hem sunucu tarafı doğrulama)

### Rol Yapısı ve Güvenlik

Uygulama `Admin`, `Veterinarian` ve `Member` olmak üzere **3 temel rol** ile çalışır. Tüm denetleyiciler `[Authorize]` / rol kontrolleriyle, tüm `Pet`, `Vaccination` ve `Appointment` işlemleri ise servis katmanında sahiplik (IDOR) doğrulamasıyla korunur. Başlangıç test hesaplarının tam listesi [Bölüm 7 — Demo Kullanıcı Hesapları](#demo-kullanıcı-hesapları-seeddata) tablosunda yer almaktadır.

> **Güvenlik Notu:** Depoda hiçbir veritabanı parolası veya API/JWT gizli anahtarı saklanmamaktadır. SQLite yerel dosyası (`*.db`) `.gitignore` ile hariç tutulur; JWT imzalama anahtarı `JwtKeyProvider` aracılığıyla ortam değişkeni / User Secrets (`Jwt:Key`) üzerinden okunur, tanımlı değilse çalışma anında bellek içi 256-bit kriptografik anahtar üretilir.

---

## 3. Veritabanı Modeli (ER Diyagramı)

Veritabanı **EF Core Code First** yaklaşımıyla `ApplicationDbContext` (`IdentityDbContext<ApplicationUser>`) üzerinden oluşturulmuştur.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur (OwnerId)"
    ApplicationUser ||--o| Veterinarian : "hekim profili (1-1)"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "gorev yapar"
    Clinic ||--o{ Appointment : "gerceklesir"
    Veterinarian ||--o{ VeterinarianService : "verebilir"
    Service ||--o{ VeterinarianService : "verilir"
    Veterinarian ||--o{ VetAvailability : "musaitlik takvimi"
    Pet ||--o{ Vaccination : "asi gecmisi"
    Pet ||--o{ Appointment : "randevu alir"
    Veterinarian ||--o{ Appointment : "bakar"
    Service ||--o{ Appointment : "uygulanir"

    ApplicationUser {
        string Id PK
        string Email
        string FullName
        string PhoneNumber
        datetime CreatedAt
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
        time OpenTime
        time CloseTime
        bool IsActive
    }

    Service {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    Veterinarian {
        int Id PK
        string UserId FK
        int ClinicId FK
        string Title
        string Specialties
        string Bio
        bool IsActive
    }

    VeterinarianService {
        int VeterinarianId PK,FK
        int ServiceId PK,FK
    }

    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }

    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }

    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
    }

    Appointment {
        int Id PK
        int ClinicId FK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime StartTime
        datetime EndTime
        int DurationMinutes
        decimal Price
        int Status
        string OwnerNotes
        string ExaminationNote
    }
```

### Temel Tasarım Kararları
- **Çakışma İndeksi:** `Appointments` tablosunda `(VeterinarianId, StartTime, EndTime)` bileşik indeksi tanımlıdır; çakışma hesabı `existing.StartTime < newEnd && newStart < existing.EndTime` kuralıyla hizmet süresini dahil eder.
- **Süre & Ücret Snapshot'ı:** Hizmet ücreti veya süresi ileride değişse dahi geçmiş randevular ve ciro raporları etkilenmesin diye `DurationMinutes` ve `Price` randevu kaydında saklanır.
- **Silme Bütünlüğü:** Bağlı randevusu bulunan klinik, hizmet, veteriner veya evcil hayvan kayıtlarının silinmesi hem veritabanında (`DeleteBehavior.Restrict`) hem servis katmanında açıklayıcı uyarı mesajıyla engellenir.
- **IDOR Koruması:** Tüm `Pet`, `Vaccination` ve `Appointment` işlemlerinde sahiplik/rol kontrolü servis katmanında yapılır; bir üye adres çubuğunda `id` değiştirerek başka bir üyenin kaydına erişmeye çalışırsa `403 Forbidden` (`AccessDenied`) döner.

---

## 4. Uygulama Ekran Görüntüleri

### Ana Sayfa (Aktif Klinikler, Hekimler ve Hizmetler)
![Ana Sayfa](docs/screenshots/vetflow_home.png)

### Hayvan Sahibi — Evcil Hayvan Detayı, Aşı Takvimi ve Muayene Geçmişi
![Evcil Hayvan Detay ve Aşı Takvimi](docs/screenshots/vetflow_pet_details.png)

### Çakışma Kontrollü Randevu Alma (Canlı Uygun Saat Önerileri)
*(Hizmet süresi, hekim müsaitliği ve mevcut randevular dikkate alınarak yalnızca uygun saatler canlı olarak listelenir.)*
![Randevu Alma](docs/screenshots/vetflow_appointment_create.png)

### Veteriner Hekim Çalışma Paneli (`/VetPanel` — Onay/Red & Muayene Notu)
![Veteriner Hekim Paneli](docs/screenshots/vetflow_vet_panel.png)

### Admin Paneli — Canlı REST API Tüketen Raporlama ve Ciro Ekranı (`/Reports`)
![Admin Raporlar ve REST API](docs/screenshots/vetflow_admin_reports.png)

---

## 5. Raporlama ve REST API

Tüm REST API uçları **Entity yerine DTO** döndürür, **LINQ** sorgularıyla filtreleme/gruplama yapar ve standart HTTP durum kodlarını (`200 OK`, `201 Created`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`) kullanır.

| Metot | Uç (Endpoint) | Açıklama | Yetki |
|---|---|---|---|
| `POST` | `/api/auth/login` | E-posta/şifre doğrulayıp JWT Bearer token döndürür | Herkese Açık |
| `GET` | `/api/veterinarians?clinicId=&specialty=&serviceId=` | Aktif veteriner hekimleri LINQ filtreleme ile DTO olarak listeler | Herkese Açık |
| `GET` | `/api/veterinarians/available?serviceId={id}&date={yyyy-MM-dd}` | Seçilen gün ve hizmet için uygun hekimleri ve boş saat dilimlerini getirir | Herkese Açık |
| `GET` | `/api/pets/{id}/vaccinations` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döndürür | Giriş / IDOR |
| `GET` | `/api/appointments/{id}` | Randevu detayını DTO olarak döndürür | Giriş / IDOR |
| `POST` | `/api/appointments` | Ortak servisle çakışma kontrollü randevu oluşturur (`201 Created`) | Giriş / IDOR |
| `GET` | `/api/reports/revenue?clinicId=&startDate=&endDate=` | Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ `GroupBy`) | `Admin` |

### Örnek REST API İstek ve Cevapları

**1) Uygun Hekim ve Saatleri Sorgulama (`200 OK`)**
```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-18 HTTP/1.1
Host: localhost:5050
```
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Selin Kaya",
    "title": "Uzm. Vet. Hek.",
    "specialties": "Küçük Hayvan, Cerrahi, Aşı Takibi",
    "clinicId": 1,
    "clinicName": "VetFlow Merkez Kliniği",
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "price": 600,
    "date": "2026-12-18",
    "availableTimes": [
      "09:00", "09:30", "10:00", "10:30", "11:00", "11:30",
      "12:00", "12:30", "13:00", "13:30", "14:00", "14:30",
      "15:30", "16:00", "16:30"
    ]
  }
]
```

**2) Hizmet Türüne Göre Randevu Sayısı ve Ciro Raporu (`200 OK` — Admin JWT ile)**
```http
GET /api/reports/revenue HTTP/1.1
Host: localhost:5050
Authorization: Bearer <admin-jwt-token>
```
```json
{
  "clinicFilter": null,
  "startDate": null,
  "endDate": null,
  "grandTotalAppointments": 4,
  "grandCompletedAppointments": 2,
  "grandTotalRevenue": 2500,
  "grandCompletedRevenue": 1450,
  "services": [
    {
      "serviceId": 1,
      "serviceName": "Genel Muayene",
      "clinicName": "VetFlow Merkez Kliniği",
      "totalAppointments": 2,
      "approvedOrCompletedCount": 1,
      "completedCount": 1,
      "totalRevenue": 1200,
      "completedRevenue": 600
    },
    {
      "serviceId": 5,
      "serviceName": "Tıraş ve Bakım",
      "clinicName": "VetFlow Adapazarı Şubesi",
      "totalAppointments": 1,
      "approvedOrCompletedCount": 1,
      "completedCount": 1,
      "totalRevenue": 850,
      "completedRevenue": 850
    },
    {
      "serviceId": 2,
      "serviceName": "Aşı Uygulaması",
      "clinicName": "VetFlow Merkez Kliniği",
      "totalAppointments": 1,
      "approvedOrCompletedCount": 0,
      "completedCount": 0,
      "totalRevenue": 450,
      "completedRevenue": 0
    }
  ]
}
```

---

## 6. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol)

VetFlow, resmi **`ModelContextProtocol.AspNetCore` (`2.4.1`)** kütüphanesi ile `/mcp` adresinde Streamable HTTP tabanlı bir MCP sunucusu barındırır (`VetFlow/Mcp/VetFlowMcpTools.cs`).

- **Yetkilendirme:** `/mcp` ucu `RequireAuthorization` ile korunur; geçerli bir `Authorization: Bearer <jwt>` başlığı olmadan gelen istekler `401 Unauthorized` döndürür.
- **Kullanıcı İzolasyonu:** Araçlar `IHttpContextAccessor` üzerinden oturum açmış kullanıcının kimliğini alır ve yalnızca o kullanıcının kendi evcil hayvanlarını/aşılarını/randevularını döndürür.
- **Ortak Servis Katmanı:** Tüm araçlar doğrudan `IServiceCatalogService`, `IPetService`, `IAppointmentService` ve `IReportService` servislerini çağırır; iş kuralları MVC ve REST API ile tek merkezden yönetilir.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
|---|---|---|---|
| `hizmetleri_listele` | Okuma | `klinikId?` | Aktif klinik hizmetlerini (`hizmetId`, süre, ücret) listeler |
| `hayvanlarim` | Okuma | — | Giriş yapmış kullanıcının kayıtlı evcil hayvanlarını döndürür |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`yyyy-MM-dd`) | O gün müsait olan veteriner hekimleri ve boş saatleri listeler |
| `asi_takvimi` | Okuma | `hayvanAdi` | Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döndürür |
| `randevu_olustur` | **Veri Yazma** | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat`, `not?` | `"Bekliyor"` durumunda randevu oluşturur; saat çakışması/müsaitlik sorunu varsa nedenini açıklar |

### MCP Inspector ile Test ve Ekran Görüntüsü

1. Uygulamayı başlatın (`dotnet run --project VetFlow --urls http://localhost:5050`).
2. `POST http://localhost:5050/api/auth/login` ucundan ilgili üyenin (`uye@vetflow.local` / `uye123`) JWT token'ını alın.
3. `npx @modelcontextprotocol/inspector` komutunu çalıştırın; **Streamable HTTP** türünde `http://localhost:5050/mcp` sunucusunu ekleyin ve **Settings → Custom Headers** bölümünden `Authorization: Bearer <token>` başlığını girip bağlanın.

![MCP Inspector — VetFlow-MCP asi_takvimi(Pamuk) Çağrısı](docs/screenshots/06_mcp_inspector.png)

**Çakışma Kontrolü Örnek MCP Yanıtı (`randevu_olustur` aynı saat aralığına tekrar çağrıldığında):**
```json
{
  "basarili": false,
  "hata": "Çakışma tespit edildi: Uzm. Vet. Hek. Selin Kaya hekiminin 15:00 - 15:30 arasında başka bir randevusu bulunuyor (Genel Muayene süresi: 30 dk)."
}
```

---

## 7. Kurulum, Çalıştırma ve Demo Hesaplar

### Gereksinimler
- **`.NET 10 SDK`** (`net10.0` — proje `global.json` ile `.NET 10 LTS` sürümüne sabitlidir)
- **Veritabanı:** **SQLite** (harici SQL Server kurulumu gerektirmez; uygulama açılışında `vetflow.db` otomatik oluşturulur)
- *(İsteğe bağlı, MCP Inspector testi için)* **`Node.js`** (`npx @modelcontextprotocol/inspector`)

### Gizli Anahtarlar ve Veritabanı Yapılandırması

Güvenlik gereği veritabanı dosyası (`*.db`) ve JWT imza anahtarı depoda tutulmaz. İsteğe bağlı olarak sabit bir JWT anahtarı tanımlamak için `VetFlow` proje dizini içinde `dotnet user-secrets` (veya ortam değişkeni `Jwt__Key`) kullanılabilir:

```powershell
cd VetFlow
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "<EN_AZ_32_KARAKTERLIK_GIZLI_ANAHTAR>"
```

*(Bu adım opsiyoneldir: `Jwt:Key` tanımlı değilse `JwtKeyProvider` çalışma anında bellek içi güvenli 256-bit kriptografik anahtar üretir; ek bir yapılandırma olmadan doğrudan çalıştırılabilir.)*

### Uygulamayı Çalıştırma

Uygulama açılışında `SeedData.InitializeAsync` otomatik olarak EF Core migration'larını uygular (`Database.MigrateAsync`) ve roller, klinikler, hizmetler, veteriner hekimler, müsaitlik saatleri, demo üyeler, evcil hayvanlar, aşı kayıtları ile örnek randevuları idempotent biçimde oluşturur:

```powershell
git clone https://github.com/nazliaykac/Nazl-Ayka--VetFlow.git
cd Nazl-Ayka--VetFlow
dotnet run --project VetFlow --urls http://localhost:5050
```

- **Web Arayüzü & REST API (HTTP):** `http://localhost:5050` *(veya `--urls` verilmezse `launchSettings.json` ile `http://localhost:5062` / `https://localhost:7118`)*
- **MCP Sunucu Ucu (Streamable HTTP):** `http://localhost:5050/mcp`
- **MCP Inspector ile Test:**

```powershell
npx @modelcontextprotocol/inspector
```

*(Bağlantı ayarları: Transport Type `Streamable HTTP`, URL `http://localhost:5050/mcp`, Custom Header `Authorization: Bearer <JwtToken>` — token `POST /api/auth/login` ucundan alınır.)*

### Demo Kullanıcı Hesapları (`SeedData`)

| Rol | E-posta | Şifre | Açıklama / Örnek Kapsam |
|---|---|---|---|
| **Admin** | `b241200049@sakarya.edu.tr` | `sau` | **Nazlı Aykaç (Admin)** — Çoklu klinik, hizmet, veteriner ve müsaitlik CRUD, tüm randevu yönetimi, Raporlar ve REST API |
| **Veterinarian** | `selin.kaya@vetflow.local` | `vet123` | **Uzm. Vet. Hek. Selin Kaya** — *VetFlow Merkez Kliniği* (Küçük Hayvan, Cerrahi, Aşı Takibi; Pzt–Cum 09:00–17:00), `/VetPanel` üzerinden kendi randevularını onaylama/reddetme ve muayene notu girme |
| **Veterinarian** | `emre.demir@vetflow.local` | `vet123` | **Vet. Hek. Emre Demir** — *VetFlow Adapazarı Şubesi* (Dermatoloji, Egzotik Hayvan, Bakım; Pzt–Cum 10:00–18:00), yalnızca kendi randevularının yönetimi |
| **Veterinarian** | `zeynep.arslan@vetflow.local` | `vet123` | **Uzm. Vet. Hek. Zeynep Arslan** — *VetFlow Merkez Kliniği* (Diş Sağlığı, İç Hastalıkları, Genel Muayene; Pzt–Cum 10:00–18:00), yalnızca kendi randevularının yönetimi |
| **Veterinarian** | `burak.yilmaz@vetflow.local` | `vet123` | **Vet. Hek. Burak Yılmaz** — *VetFlow Adapazarı Şubesi* (Ortopedi, Dermatoloji, Tıraş ve Bakım; Sal–Cmt 09:00–17:00), yalnızca kendi randevularının yönetimi |
| **Member (Demo 1)** | `uye@vetflow.local` | `uye123` | **Ayşe Yılmaz** — Kayıtlı evcil hayvanları (*Pamuk*, *Karabaş*), aşı takvimi, geçmiş/bekleyen randevular ve MCP testi (IDOR korumalı) |
| **Member (Demo 2)** | `uye2@vetflow.local` | `uye123` | **Mehmet Kaya** — Kayıtlı evcil hayvanı (*Boncuk* — Tekir Kedi), aşı takvimi, randevu oluşturma/iptal ve üyeler arası IDOR izolasyon testi |
