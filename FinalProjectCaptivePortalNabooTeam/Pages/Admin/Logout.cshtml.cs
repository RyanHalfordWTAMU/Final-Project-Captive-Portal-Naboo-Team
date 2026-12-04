using FinalProjectCaptivePortalNabooTeam.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinalProjectCaptivePortalNabooTeam.Pages.Admin;

public sealed class LogoutModel : PageModel
{
    public IActionResult OnGet()
    {
        Response.Headers["Allow"] = "POST";
        return StatusCode(StatusCodes.Status405MethodNotAllowed);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return LocalRedirect(PortalContract.Routes.AdminLogin);
    }
}
