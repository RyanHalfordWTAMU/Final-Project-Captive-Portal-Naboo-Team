using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.EntityFrameworkCore;
using FinalProjectCaptivePortalNabooTeam.Contracts;
using Microsoft.AspNetCore.Authentication.Cookies;
using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder(
        PortalContract.Routes.AdminHome, PortalContract.AuthNames.AdminPolicy);
});
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("CaptivePortal")
        ?? "Data Source=captive-portal.db";
    options.UseSqlite(connectionString);
});
builder.Services.AddScoped<IGuestSubmissionService, GuestSubmissionService>();
builder.Services.AddScoped<IAdvertisementService, AdvertisementService>();
builder.Services.AddScoped<IAdminCredentialService, AdminCredentialService>();
builder.Services.AddScoped<IPasswordHasher<AdminAccount>, PasswordHasher<AdminAccount>>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = PortalContract.AuthNames.AdminCookie;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = PortalContract.Routes.AdminLogin;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PortalContract.AuthNames.AdminPolicy,
        policy => policy.RequireRole(PortalContract.AuthNames.AdminRole));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(db);

    var adminUsername = app.Configuration["Admin:Username"];
    var adminPassword = app.Configuration["Admin:Password"];
    if (string.IsNullOrWhiteSpace(adminUsername) && string.IsNullOrWhiteSpace(adminPassword))
    {
        if (!await db.AdminAccounts.AnyAsync())
        {
            app.Logger.LogWarning(
                "No admin account is configured. Set Admin:Username and Admin:Password before the first admin sign-in.");
        }
    }
    else if (string.IsNullOrWhiteSpace(adminUsername) || string.IsNullOrWhiteSpace(adminPassword))
    {
        throw new InvalidOperationException(
            "Both Admin:Username and Admin:Password must be configured together.");
    }
    else
    {
        var adminCredentials = scope.ServiceProvider.GetRequiredService<IAdminCredentialService>();
        await adminCredentials.SeedConfiguredAdminAsync(adminUsername, adminPassword);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();
