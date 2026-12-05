# VetFlow — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** VetFlow — Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** B241200049 — Nazlı Aykaç
- **Ders Grubu:** A
- **GitHub Bağlantısı:** https://github.com/nazliaykac/Nazl-Ayka--VetFlow

---

## Proje Hakkında

**VetFlow**, Sakarya Üniversitesi 2026–2027 Güz Dönemi **Web Programlama** dersi proje ödevi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen çoklu klinik destekli bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; veteriner kliniklerinin çalışma saatleri ve hizmetlerini, veteriner hekimlerin uzmanlık alanları ile müsaitlik takvimlerini, hayvan sahiplerinin evcil hayvan profillerini, aşı takvimlerini, muayene notlarını ve çakışma kontrollü randevu süreçlerini tek bir çatı altında yönetir. Ayrıca **REST API** (LINQ tabanlı filtreleme ve raporlama) ve **MCP (Model Context Protocol)** sunucusu sayesinde yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector vb.) kullanıcı yetkisi dahilinde doğrudan uygulama servisleriyle etkileşime geçmesini sağlar.

---

## Temel Özellikler

- **Çoklu Klinik ve Hizmet Yönetimi:** Farklı veteriner klinikleri, çalışma saatleri ve sundukları hizmetler (muayene, aşı, kısırlaştırma, diş temizliği, bakım vb.) süre ve ücret bilgileriyle tanımlanır.
- **Veteriner Hekim Yönetimi:** Hekimlerin uzmanlık alanları, verebildikleri hizmetler ve gün/saat bazlı müsaitlik aralıkları yönetilir.
- **Hayvan Sahibi ve Evcil Hayvan Takibi:** Üyeler birden fazla evcil hayvan (tür, ırk, doğum tarihi, kilo, fotoğraf) ve aşı kaydı (aşı adı, yapıldığı tarih, bir sonraki doz tarihi) takip edebilir; tamamlanan randevulara hekimler muayene notu ekleyebilir.
- **Çakışma Kontrollü Randevu Sistemi:** Hizmet süresi hesaba katılarak hekim müsaitliği ve mevcut randevular kontrol edilir; randevular `Bekliyor` durumunda oluşturulur, Admin veya ilgili Veteriner tarafından onaylanır/reddedilir.
- **Rol Bazlı Yetkilendirme (ASP.NET Core Identity):** `Admin`, `Veterinarian` ve `Member` rolleri ile kaynak bazlı erişim kontrolü (IDOR koruması).
- **Raporlama ve REST API:** DTO tabanlı, LINQ sorguları ile filtrelenen ve standart HTTP durum kodları döndüren API uçları.
- **Yapay Zekâ Entegrasyonu (MCP Sunucusu):** `ModelContextProtocol.AspNetCore` ile geliştirilen, yetkilendirme korumalı ve MVC/API ile aynı iş kuralı servis katmanını paylaşan MCP araçları (`uygun_saatler`, `asi_takvimi`, `randevu_olustur` vb.).

---

## Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core (Code First, Migration), LINQ
- **Kimlik Doğrulama:** ASP.NET Core Identity
- **Yapay Zekâ / MCP:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

---

## Geliştirme Durumu

Proje geliştirme aşamasındadır. Veritabanı ER diyagramı, uygulama ekran görüntüleri, REST API uç örnekleri ve MCP istemci test görüntüleri ilgili modüller tamamlandıkça bu dokümana eklenecektir.
