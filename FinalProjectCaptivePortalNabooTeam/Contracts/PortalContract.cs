
namespace FinalProjectCaptivePortalNabooTeam.Contracts;

public static class PortalContract
{
    public static class ConfigKeys
    {
        public const string BrandLogoPath = "Brand:LogoPath";
    }

    public static class TempDataKeys
    {
        public const string Success = "Success";
        public const string Error = "Error";
    }

    public static class ViewDataKeys
    {
        public const string Title = "Title";
    }

    public static class Routes
    {
        public const string AdminHome = "/Admin";
        public const string AdminLogin = "/Admin/Login";
        public const string AdminLogout = "/Admin/Logout";
        public const string AdminAds = "/Admin/Ads";
        public const string AdminEmails = "/Admin/Subscribers";
        public const string EmailCsvDownload = AdminEmails + "?handler=" + DownloadHandler;
        public const string DownloadHandler = "Download";
        public const string AdImages = "/uploads/ads";
    }

    public static class AdUploadRules
    {
        public const int MaxTitleLength = 100;
        public const int MaxLinkLength = 500;

        // Provisional until the product owner approves the upload limits.
        public const int MaxAdBytes = 5 * 1024 * 1024;
        public const int MaxAdDimension = 4000;

        public static bool IsValidLink(string? link) =>
            string.IsNullOrWhiteSpace(link) ||
            (Uri.TryCreate(link, UriKind.Absolute, out var uri) &&
             (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
             !string.IsNullOrEmpty(uri.Host));
    }

    public static class AuthNames
    {
        public const string AdminCookie = "WtPortal.Admin";
        public const string AdminRole = "Admin";
        public const string AdminPolicy = "AdminOnly";
    }

    public static class LoginLimits
    {
        public const int RequestsPerMinute = 10;
        public const int MaxFailedLogins = 5;
        public const int LockoutMinutes = 15;
    }

    public static class PageNames
    {
        public const string GuestHome = "/Index";
        public const string AdminHome = "/Admin/Index";
        public const string AdminLogout = "/Admin/Logout";
        public const string AdminAds = "/Admin/Ads";
        public const string AdminEmails = Routes.AdminEmails;
    }

    public static class EmailExportColumns
    {
        public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
        {
            "Email", "Venue", "TermsVersion", "TermsAcceptedAtUtc",
            "FirstSeenUtc", "LastSeenUtc", "VisitCount"
        });
    }
}
