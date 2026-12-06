using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetFlow.Models.Entities;

namespace VetFlow.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        // 1. Roller
        string[] roles = [Roles.Admin, Roles.Veterinarian, Roles.Member];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Zorunlu Admin hesabı (b241200049@sakarya.edu.tr / sau)
        await EnsureUserAsync(
            userManager,
            email: "b241200049@sakarya.edu.tr",
            fullName: "Nazlı Aykaç (Admin)",
            password: "sau",
            role: Roles.Admin);

        // 3. Örnek Klinikler
        if (!await context.Clinics.AnyAsync())
        {
            var merkezKlinik = new Clinic
            {
                Name = "VetFlow Merkez Kliniği",
                Address = "Kemalpaşa Mah. Üniversite Cad. No:42, Serdivan / Sakarya",
                Phone = "0264 555 01 01",
                Email = "merkez@vetflow.local",
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(19, 0),
                IsActive = true
            };

            var serdivanKlinik = new Clinic
            {
                Name = "VetFlow Adapazarı Şubesi",
                Address = "Cumhuriyet Mah. Çark Cad. No:118, Adapazarı / Sakarya",
                Phone = "0264 555 02 02",
                Email = "adapazari@vetflow.local",
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(18, 0),
                IsActive = true
            };

            context.Clinics.AddRange(merkezKlinik, serdivanKlinik);
            await context.SaveChangesAsync();

            // 4. Örnek Hizmetler
            var services = new List<Service>
            {
                new()
                {
                    ClinicId = merkezKlinik.Id,
                    Name = "Genel Muayene",
                    Description = "Kapsamlı fiziksel muayene, ateş ve genel sağlık kontrolü.",
                    DurationMinutes = 30,
                    Price = 600m
                },
                new()
                {
                    ClinicId = merkezKlinik.Id,
                    Name = "Aşı Uygulaması",
                    Description = "Kuduz, karma, lösemi ve iç-dış parazit aşı uygulamaları.",
                    DurationMinutes = 20,
                    Price = 450m
                },
                new()
                {
                    ClinicId = merkezKlinik.Id,
                    Name = "Kısırlaştırma Operasyonu",
                    Description = "Anestezi öncesi kontrol ve cerrahi kısırlaştırma işlemi.",
                    DurationMinutes = 90,
                    Price = 3500m
                },
                new()
                {
                    ClinicId = merkezKlinik.Id,
                    Name = "Diş Temizliği",
                    Description = "Ultrasonik tartar temizliği ve ağız sağlığı bakımı.",
                    DurationMinutes = 45,
                    Price = 1400m
                },
                new()
                {
                    ClinicId = serdivanKlinik.Id,
                    Name = "Tıraş ve Bakım",
                    Description = "Tüy kesimi, banyo, kulak ve tırnak bakımı.",
                    DurationMinutes = 60,
                    Price = 850m
                },
                new()
                {
                    ClinicId = serdivanKlinik.Id,
                    Name = "Dermatoloji Muayenesi",
                    Description = "Cilt, tüy dökülmesi ve alerji incelemesi.",
                    DurationMinutes = 30,
                    Price = 750m
                }
            };

            context.Services.AddRange(services);
            await context.SaveChangesAsync();

            // 5. Örnek Veteriner Hekimler
            var vetUser1 = await EnsureUserAsync(
                userManager,
                email: "selin.kaya@vetflow.local",
                fullName: "Selin Kaya",
                password: "vet123",
                role: Roles.Veterinarian);

            var vetUser2 = await EnsureUserAsync(
                userManager,
                email: "emre.demir@vetflow.local",
                fullName: "Emre Demir",
                password: "vet123",
                role: Roles.Veterinarian);

            var vet1 = new Veterinarian
            {
                UserId = vetUser1.Id,
                ClinicId = merkezKlinik.Id,
                Title = "Uzm. Vet. Hek.",
                Specialties = "Küçük Hayvan, Cerrahi, Aşı Takibi",
                Bio = "10 yılı aşkın süredir küçük hayvan iç hastalıkları ve cerrahi alanında görev yapmaktadır."
            };

            var vet2 = new Veterinarian
            {
                UserId = vetUser2.Id,
                ClinicId = serdivanKlinik.Id,
                Title = "Vet. Hek.",
                Specialties = "Dermatoloji, Egzotik Hayvan, Bakım",
                Bio = "Dermatoloji ve egzotik hayvan sağlığı konularında uzmanlaşmıştır."
            };

            context.Veterinarians.AddRange(vet1, vet2);
            await context.SaveChangesAsync();

            // Hekim - Hizmet eşleştirmeleri
            foreach (var svc in services.Where(s => s.ClinicId == merkezKlinik.Id))
            {
                context.VeterinarianServices.Add(new VeterinarianService
                {
                    VeterinarianId = vet1.Id,
                    ServiceId = svc.Id
                });
            }

            foreach (var svc in services.Where(s => s.ClinicId == serdivanKlinik.Id))
            {
                context.VeterinarianServices.Add(new VeterinarianService
                {
                    VeterinarianId = vet2.Id,
                    ServiceId = svc.Id
                });
            }

            // Hekim Haftalık Müsaitlik Saatleri (Pazartesi - Cuma)
            DayOfWeek[] weekdays =
            [
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday
            ];

            foreach (var day in weekdays)
            {
                context.VetAvailabilities.Add(new VetAvailability
                {
                    VeterinarianId = vet1.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0)
                });

                context.VetAvailabilities.Add(new VetAvailability
                {
                    VeterinarianId = vet2.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(18, 0)
                });
            }

            await context.SaveChangesAsync();

            // 6. Örnek Hayvan Sahibi (Üye), Evcil Hayvan ve Aşı Kayıtları
            var memberUser = await EnsureUserAsync(
                userManager,
                email: "uye@vetflow.local",
                fullName: "Ayşe Yılmaz",
                password: "uye123",
                role: Roles.Member);

            var pamuk = new Pet
            {
                OwnerId = memberUser.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "British Shorthair",
                BirthDate = new DateOnly(2023, 5, 14),
                WeightKg = 4.2m
            };

            var karabas = new Pet
            {
                OwnerId = memberUser.Id,
                Name = "Karabaş",
                Species = "Köpek",
                Breed = "Golden Retriever",
                BirthDate = new DateOnly(2022, 3, 20),
                WeightKg = 28.5m
            };

            context.Pets.AddRange(pamuk, karabas);
            await context.SaveChangesAsync();

            context.Vaccinations.AddRange(
                new Vaccination
                {
                    PetId = pamuk.Id,
                    VaccineName = "Karma Aşı",
                    AdministeredDate = new DateOnly(2026, 6, 15),
                    NextDueDate = new DateOnly(2027, 6, 15),
                    Notes = "Yıllık tekrar dozu sorunsuz uygulandı."
                },
                new Vaccination
                {
                    PetId = pamuk.Id,
                    VaccineName = "Kuduz Aşısı",
                    AdministeredDate = new DateOnly(2025, 12, 20),
                    NextDueDate = new DateOnly(2026, 12, 20),
                    Notes = "Yaklaşan yıllık kuduz aşısı."
                },
                new Vaccination
                {
                    PetId = karabas.Id,
                    VaccineName = "İç-Dış Parazit",
                    AdministeredDate = new DateOnly(2026, 10, 10),
                    NextDueDate = new DateOnly(2027, 1, 10),
                    Notes = "3 aylık düzenli parazit koruması."
                });

            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
