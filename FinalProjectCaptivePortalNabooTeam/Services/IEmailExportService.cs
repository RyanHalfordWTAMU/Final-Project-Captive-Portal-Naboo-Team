namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed record ExportFile(byte[] Content, string ContentType, string FileName);

public interface IEmailExportService
{
    ExportFile Export(IReadOnlyList<GuestSubmissionExportRecord> records, DateTime exportedAtUtc);
}
