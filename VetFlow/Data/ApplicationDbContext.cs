using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetFlow.Models.Entities;

namespace VetFlow.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(u => u.McpApiKey).IsUnique();
        });

        builder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(10, 2);
            entity.HasOne(s => s.Clinic)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasIndex(v => v.UserId).IsUnique();

            entity.HasOne(v => v.User)
                .WithOne(u => u.VeterinarianProfile)
                .HasForeignKey<Veterinarian>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.ServiceId });

            entity.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianServices)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.Service)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VetAvailability>(entity =>
        {
            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.WeightKg).HasPrecision(5, 2);

            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Vaccination>(entity =>
        {
            entity.HasOne(v => v.Pet)
                .WithMany(p => p.Vaccinations)
                .HasForeignKey(v => v.PetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.Price).HasPrecision(10, 2);

            entity.HasOne(a => a.Clinic)
                .WithMany(c => c.Appointments)
                .HasForeignKey(a => a.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(a => new { a.VeterinarianId, a.StartTime, a.EndTime });
        });
    }
}
