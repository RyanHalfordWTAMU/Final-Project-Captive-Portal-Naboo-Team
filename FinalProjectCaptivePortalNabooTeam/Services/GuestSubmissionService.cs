using System.Net.Mail;
using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed class GuestSubmissionService(ApplicationDbContext db) : IGuestSubmissionService
{
    public async Task<SubmissionResult> AddAsync(
        string email,
        bool termsAccepted,
        bool? recruitmentMarketingConsent = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new SubmissionResult(false, "Email address is required.");
        }

        email = email.Trim();
        if (email.Length > 320 || !IsValidEmail(email))
        {
            return new SubmissionResult(false, "Enter a valid email address.");
        }

        if (!termsAccepted)
        {
            return new SubmissionResult(false, "The acceptable-use terms must be accepted.");
        }

        var now = DateTime.UtcNow;
        var submission = new GuestSubmission
        {
            Email = email,
            SubmittedAtUtc = now,
            TermsAccepted = true,
            TermsAcceptedAtUtc = now,
            RecruitmentMarketingConsent = recruitmentMarketingConsent
        };

        db.GuestSubmissions.Add(submission);
        await db.SaveChangesAsync(cancellationToken);

        return new SubmissionResult(true, "Email address submitted successfully.", submission.Id);
    }

    public async Task<IReadOnlyList<GuestSubmission>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await db.GuestSubmissions
            .AsNoTracking()
            .OrderByDescending(x => x.SubmittedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<int> GetCountAsync(CancellationToken cancellationToken = default) =>
        db.GuestSubmissions.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<GuestSubmissionExportRecord>> GetExportRecordsAsync(
        CancellationToken cancellationToken = default)
    {
        return await db.GuestSubmissions
            .AsNoTracking()
            .OrderByDescending(x => x.SubmittedAtUtc)
            .Select(x => new GuestSubmissionExportRecord(
                x.Id,
                x.Email,
                x.SubmittedAtUtc,
                x.TermsAccepted,
                x.TermsAcceptedAtUtc,
                x.RecruitmentMarketingConsent))
            .ToListAsync(cancellationToken);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);
            return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
