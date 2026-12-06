using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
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
