using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<GuestSubmission> GuestSubmissions => Set<GuestSubmission>();
    public DbSet<Advertisement> Advertisements => Set<Advertisement>();
    public DbSet<AdminAccount> AdminAccounts => Set<AdminAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GuestSubmission>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).IsRequired().HasMaxLength(320);
            entity.Property(x => x.SubmittedAtUtc).IsRequired();
            entity.HasIndex(x => x.SubmittedAtUtc);
        });

        modelBuilder.Entity<Advertisement>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.ImageReference).IsRequired().HasMaxLength(2048);
            entity.Property(x => x.LinkUrl).HasMaxLength(500);
            entity.Property(x => x.StoredFileName).HasMaxLength(100);
            entity.Property(x => x.ContentType).HasMaxLength(50);
            entity.HasIndex(x => x.StoredFileName).IsUnique();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.AlternateText).HasMaxLength(500);
            entity.Property(x => x.CreatedAtUtc).IsRequired();
            entity.HasIndex(x => x.IsActive);
        });

        modelBuilder.Entity<AdminAccount>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Username).IsRequired().HasMaxLength(100);
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.FailedLoginCount).IsConcurrencyToken();
            entity.Property(x => x.LockoutEndUtc).IsConcurrencyToken();
            entity.HasIndex(x => x.Username).IsUnique();
        });
    }
}
