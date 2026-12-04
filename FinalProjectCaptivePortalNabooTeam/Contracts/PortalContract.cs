
namespace FinalProjectCaptivePortalNabooTeam.Contracts;

public static class PortalContract
{
    public static class Routes
    {
        public const string AdminHome = "/Admin";
        public const string AdminLogin = "/Admin/Login";
        public const string AdminLogout = "/Admin/Logout";
    }

    public static class AuthNames
    {
        public const string AdminCookie = "WtPortal.Admin";
        public const string AdminRole = "Admin";
        public const string AdminPolicy = "AdminOnly";
    }

    public static class PageNames
    {
        public const string AdminHome = "/Admin/Index";
        public const string AdminLogout = "/Admin/Logout";
    }
}
