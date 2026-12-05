using System.Text;
using FinalProjectCaptivePortalNabooTeam.Services;

namespace FinalProjectCaptivePortalNabooTeam.Tests;

public sealed class CsvExporterTests
{
    private static readonly DateTime AcceptedAt = new(2026, 12, 4, 1, 2, 3, DateTimeKind.Utc);
    private readonly CsvEmailExportService _exporter = new();

    [Fact]
    public void ExportUsesContractColumnsAndKeepsRepeatedSubmissionsInEmailOrder()
    {
        var export = _exporter.Export(
            [Record("z@example.com", AcceptedAt), Record("A@example.com", null),
                Record("A@example.com", AcceptedAt)], AcceptedAt);

        Assert.Equal("text/csv; charset=utf-8", export.ContentType);
        Assert.Equal("wt-guest-emails-2026-12-04.csv", export.FileName);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, export.Content[..3]);
        Assert.Equal(
            "Email,Venue,TermsVersion,TermsAcceptedAtUtc,FirstSeenUtc,LastSeenUtc,VisitCount\r\n" +
            "A@example.com,,,,,,\r\n" +
            "A@example.com,,,2026-12-04 01:02:03Z,,,\r\n" +
            "z@example.com,,,2026-12-04 01:02:03Z,,,\r\n",
            Encoding.UTF8.GetString(export.Content[3..]));
    }

    [Theory]
    [InlineData("=guest@example.com", "'=guest@example.com")]
    [InlineData("+guest@example.com", "'+guest@example.com")]
    [InlineData("-guest@example.com", "'-guest@example.com")]
    [InlineData("@guest@example.com", "'@guest@example.com")]
    [InlineData("\"guest,one\"@example.com", "\"\"\"guest,one\"\"@example.com\"")]
    [InlineData("=guest\r\nname", "\"'=guest\r\nname\"")]
    public void ExportEscapesSpreadsheetFormulasAndCsvSpecialCharacters(string value, string expected)
    {
        var export = _exporter.Export([Record(value, null)], AcceptedAt);

        Assert.EndsWith("\r\n" + expected + ",,,,,,\r\n", Encoding.UTF8.GetString(export.Content));
    }

    private static GuestSubmissionExportRecord Record(string email, DateTime? acceptedAt) =>
        new(1, email, AcceptedAt, true, acceptedAt, null);
}
