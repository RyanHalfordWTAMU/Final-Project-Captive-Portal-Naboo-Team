namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed record GuestSubmissionExportRecord(
    int Id,
    string Email,
    DateTime SubmittedAtUtc,
    bool TermsAccepted,
    DateTime? TermsAcceptedAtUtc,
    bool? RecruitmentMarketingConsent);
