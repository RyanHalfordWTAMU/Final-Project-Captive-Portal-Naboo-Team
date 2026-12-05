using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FinalProjectCaptivePortalNabooTeam.Contracts;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinalProjectCaptivePortalNabooTeam.Pages.Admin;

[AllowAnonymous]
public sealed class LoginModel(IAdminCredentialService adminCredentials) : PageModel
{
    [BindProperty]
    [Required]
    [StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [BindProperty]
    [Required]
    public string Password { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!await adminCredentials.VerifyAsync(Username, Password, cancellationToken))
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return Page();
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, Username.Trim()),
            new Claim(ClaimTypes.Role, PortalContract.AuthNames.AdminRole)
        ],
        CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (ReturnUrl is null || !Url.IsLocalUrl(ReturnUrl))
        {
            return LocalRedirect(PortalContract.Routes.AdminHome);
        }

        var logoutPath = Url.Content("~" + PortalContract.Routes.AdminLogout);
        if (Uri.TryCreate(new Uri("https://localhost"), Url.Content(ReturnUrl), out var target) &&
            string.Equals(target.LocalPath.TrimEnd('/'), logoutPath, StringComparison.OrdinalIgnoreCase))
        {
            return LocalRedirect(PortalContract.Routes.AdminHome);
        }

        return LocalRedirect(ReturnUrl);
    }
}
