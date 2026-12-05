using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinalProjectCaptivePortalNabooTeam.Pages.Admin;

public sealed class SubscribersModel(
    IGuestSubmissionService submissions,
    IEmailExportService exporter) : PageModel
{
    public async Task<IActionResult> OnGetDownloadAsync(CancellationToken cancellationToken)
    {
        var records = await submissions.GetExportRecordsAsync(cancellationToken);
        var export = exporter.Export(records, DateTime.UtcNow);
        Response.Headers.CacheControl = "no-store";
        return File(export.Content, export.ContentType, export.FileName);
    }
}
