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
    public bool IsRegistered { get; private set; }
    public string? RegisteredEmail { get; private set; }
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

        // Only the confirmation state is shown after the shared service successfully
        // validates and persists the guest submission.
        if (result.Succeeded)
        {
            IsRegistered = true;
            RegisteredEmail = Email.Trim();
            Email = string.Empty;
            TermsAccepted = false;
        }

        return Page();
    }
}
