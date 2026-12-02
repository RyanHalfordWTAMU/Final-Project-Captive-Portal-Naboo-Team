namespace FinalProjectCaptivePortalNabooTeam.Models;

public sealed class GuestSubmission
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;

    public bool TermsAccepted { get; set; }
    public DateTime? TermsAcceptedAtUtc { get; set; }

    // Null means no recruitment-marketing consent choice was recorded.
    public bool? RecruitmentMarketingConsent { get; set; }
}
