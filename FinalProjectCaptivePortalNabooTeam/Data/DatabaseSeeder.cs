using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (!await db.Advertisements.AnyAsync())
        {
            db.Advertisements.Add(new Advertisement
            {
                Name = "WTAMU Campus",
                ImageReference = "/images/wtamu-campus-placeholder.svg",
                Description = "Discover life and learning at West Texas A&M University.",
                AlternateText = "West Texas A&M University campus advertisement",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            });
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
