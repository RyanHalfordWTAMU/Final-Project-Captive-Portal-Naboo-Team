using FinalProjectCaptivePortalNabooTeam.Models;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public interface IGuestSubmissionService
{
    Task<SubmissionResult> AddAsync(
        string email,
        bool termsAccepted,
        bool? recruitmentMarketingConsent = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GuestSubmission>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<int> GetCountAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GuestSubmissionExportRecord>> GetExportRecordsAsync(
        CancellationToken cancellationToken = default);
}
