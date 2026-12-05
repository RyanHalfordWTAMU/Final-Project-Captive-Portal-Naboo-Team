using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinalProjectCaptivePortalNabooTeam.Pages.Admin;

public sealed class DashboardModel(
    IAdvertisementService advertisements,
    IGuestSubmissionService submissions) : PageModel
{
    public int ActiveAds { get; private set; }
    public int InactiveAds { get; private set; }
    public int TotalSubmissions { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        (ActiveAds, InactiveAds) = await advertisements.GetCountsAsync(cancellationToken);
        TotalSubmissions = await submissions.GetCountAsync(cancellationToken);
    }
}
