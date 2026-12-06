using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        var seededAdvertisements = new[]
        {
            new Advertisement
            {
                Name = "WTAMU Campus",
                ImageReference = "/images/WTAMU-Campus.png",
                Description = "Discover life and learning at West Texas A&M University.",
                AlternateText = "Students walking together on a sunny college campus",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            }
        };

        foreach (var advertisement in seededAdvertisements)
        {
            if (!await db.Advertisements.AnyAsync(
                    existing => existing.ImageReference == advertisement.ImageReference))
            {
                db.Advertisements.Add(advertisement);
            }
        }

        if (!await db.GuestSubmissions.AnyAsync())
        {
            var now = DateTime.UtcNow;
            db.GuestSubmissions.Add(new GuestSubmission
            {
                Email = "demo.guest@example.com",
                SubmittedAtUtc = now,
                TermsAccepted = true,
                TermsAcceptedAtUtc = now,
                RecruitmentMarketingConsent = null
            });
        }

        await db.SaveChangesAsync();
    }
}
