using System.Globalization;
using System.Text;
using FinalProjectCaptivePortalNabooTeam.Contracts;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed class CsvEmailExportService : IEmailExportService
{
    public ExportFile Export(IReadOnlyList<GuestSubmissionExportRecord> records, DateTime exportedAtUtc)
    {
        var csv = new StringBuilder("\uFEFF");
        csv.AppendJoin(',', PortalContract.EmailExportColumns.All).Append("\r\n");

        foreach (var record in records.OrderBy(record => record.Email, StringComparer.OrdinalIgnoreCase))
        {
            var termsAcceptedAt = record.TermsAcceptedAtUtc?
                .ToString("yyyy-MM-dd HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? string.Empty;

            // The prototype stores individual submissions without venue, terms version, or visit history.
            csv.AppendJoin(',', Escape(record.Email), string.Empty, string.Empty,
                termsAcceptedAt, string.Empty, string.Empty, string.Empty).Append("\r\n");
        }

        var date = exportedAtUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new ExportFile(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8",
            $"wt-guest-emails-{date}.csv");
    }

    private static string Escape(string value)
    {
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@')
        {
            value = "'" + value;
        }

        if (value.AsSpan().IndexOfAny(",\"\r\n") >= 0)
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }
}
