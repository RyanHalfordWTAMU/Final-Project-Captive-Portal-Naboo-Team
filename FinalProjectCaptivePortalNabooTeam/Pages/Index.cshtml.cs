using FinalProjectCaptivePortalNabooTeam.Models;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinalProjectCaptivePortalNabooTeam.Pages;

public sealed class IndexModel(
    IGuestSubmissionService guestSubmissionService,
    IAdvertisementService advertisementService) : PageModel
{
    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    public bool TermsAccepted { get; set; }

    public string? Feedback { get; private set; }
    public IReadOnlyList<Advertisement> Advertisements { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Advertisements = await advertisementService.GetActiveAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await guestSubmissionService.AddAsync(
            Email,
            TermsAccepted,
            recruitmentMarketingConsent: null,
            cancellationToken);

        Feedback = result.Message;
        Advertisements = await advertisementService.GetActiveAsync(cancellationToken);
        return Page();
    }
}
