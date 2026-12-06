using System.ComponentModel.DataAnnotations;
using FinalProjectCaptivePortalNabooTeam.Contracts;
using FinalProjectCaptivePortalNabooTeam.Models;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinalProjectCaptivePortalNabooTeam.Pages.Admin;

[RequestSizeLimit(PortalContract.AdUploadRules.MaxAdBytes + 64 * 1024)]
public sealed class AdsModel(IAdvertisementService advertisements) : PageModel
{
    [BindProperty]
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(PortalContract.AdUploadRules.MaxTitleLength)]
    public string? Title { get; set; }

    [BindProperty]
    [Display(Name = "Image file")]
    public IFormFile? Image { get; set; }

    [BindProperty]
    [Display(Name = "Click-through URL (optional)")]
    [StringLength(PortalContract.AdUploadRules.MaxLinkLength)]
    public string? LinkUrl { get; set; }

    [BindProperty]
    [Display(Name = "Activate now")]
    public bool ActivateNow { get; set; }

    public Advertisement? SavedAd { get; private set; }
    public Advertisement? AdToDelete { get; private set; }
    public IReadOnlyList<Advertisement> SavedAds { get; private set; } = [];

    [TempData]
    public int? SavedAdId { get; set; }

    public async Task OnGetAsync(int? confirmDeleteId, CancellationToken cancellationToken)
    {
        SavedAds = await advertisements.GetAllAsync(cancellationToken);
        if (confirmDeleteId is int pendingId)
        {
            AdToDelete = SavedAds.FirstOrDefault(ad => ad.Id == pendingId);
            if (AdToDelete is null)
            {
                TempData[PortalContract.TempDataKeys.Error] = "That advertisement no longer exists.";
            }
        }


        if (SavedAdId is int id)
        {
            SavedAd = await advertisements.GetByIdAsync(id, cancellationToken);
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(
        [FromForm] int? adId, CancellationToken cancellationToken)
    {
        if (adId is not > 0)
        {
            TempData[PortalContract.TempDataKeys.Error] = "Choose a valid advertisement.";
        }
        else if (await advertisements.DeleteAsync(adId.Value, cancellationToken))
        {
            TempData[PortalContract.TempDataKeys.Success] = "Advertisement deleted.";
        }
        else
        {
            TempData[PortalContract.TempDataKeys.Error] = "That advertisement no longer exists.";
        }

        return RedirectToPage(PortalContract.PageNames.AdminAds);
    }

    public async Task<IActionResult> OnPostSetActiveAsync(
        [FromForm] int? adId, [FromForm] bool? isActive, CancellationToken cancellationToken)
    {
        if (adId is not > 0 || isActive is not bool desiredStatus)
        {
            TempData[PortalContract.TempDataKeys.Error] = "Choose a valid advertisement and status.";
        }
        else if (await advertisements.SetActiveAsync(adId.Value, desiredStatus, cancellationToken))
        {
            TempData[PortalContract.TempDataKeys.Success] =
                desiredStatus ? "Advertisement enabled." : "Advertisement disabled.";
        }
        else
        {
            TempData[PortalContract.TempDataKeys.Error] = "That advertisement no longer exists.";
        }

        return RedirectToPage(PortalContract.PageNames.AdminAds);
    }

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken cancellationToken)
    {
        if (Image is null || Image.Length == 0)
        {
            ModelState.AddModelError(nameof(Image), "Choose a non-empty image file.");
        }
        else if (Image.Length > PortalContract.AdUploadRules.MaxAdBytes)
        {
            ModelState.AddModelError(nameof(Image), "Choose an image up to 5 MB.");
        }

        if (!PortalContract.AdUploadRules.IsValidLink(LinkUrl))
        {
            ModelState.AddModelError(nameof(LinkUrl), "Enter an absolute HTTP or HTTPS URL.");
        }

        if (!ModelState.IsValid)
        {
            TempData[PortalContract.TempDataKeys.Error] = "The advertisement could not be saved. Check the highlighted fields.";
            SavedAds = await advertisements.GetAllAsync(cancellationToken);
            return Page();
        }

        using var content = new MemoryStream((int)Image!.Length);
        await Image.CopyToAsync(content, cancellationToken);
        var result = await advertisements.UploadAsync(
            new AdUpload(Title!, LinkUrl, content.ToArray(), ActivateNow), cancellationToken);
        if (!result.Success || result.Ad is null)
        {
            TempData[PortalContract.TempDataKeys.Error] = result.Error ?? "The advertisement could not be saved.";
            SavedAds = await advertisements.GetAllAsync(cancellationToken);
            return Page();
        }

        SavedAdId = result.Ad.Id;
        TempData[PortalContract.TempDataKeys.Success] =
            $"Saved {result.Ad.Name}. Status: {(result.Ad.IsActive ? "Active" : "Inactive")}.";
        return RedirectToPage(PortalContract.PageNames.AdminAds);
    }
}
