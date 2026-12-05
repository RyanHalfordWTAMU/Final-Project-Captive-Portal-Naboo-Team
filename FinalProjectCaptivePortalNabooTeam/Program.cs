using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.EntityFrameworkCore;
using FinalProjectCaptivePortalNabooTeam.Contracts;
using Microsoft.AspNetCore.Authentication.Cookies;
using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading.RateLimiting;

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
builder.Services.AddSingleton<IEmailExportService, CsvEmailExportService>();
builder.Services.AddScoped<IAdvertisementService, AdvertisementService>();
builder.Services.AddScoped<IAdminCredentialService, AdminCredentialService>();
builder.Services.AddScoped<IPasswordHasher<AdminAccount>, PasswordHasher<AdminAccount>>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var page = context.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>();
        if (!HttpMethods.IsPost(context.Request.Method) ||
            page?.ViewEnginePath != PortalContract.Routes.AdminLogin)
        {
            return RateLimitPartition.GetNoLimiter("other-requests");
        }

        var address = context.Connection.RemoteIpAddress;
        if (address?.IsIPv4MappedToIPv6 == true)
        {
            address = address.MapToIPv4();
        }

        return RateLimitPartition.GetFixedWindowLimiter(address?.ToString() ?? "unknown-ip",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = PortalContract.LoginLimits.RequestsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

var adsDirectory = builder.Configuration["Storage:AdsPath"] ?? "App_Data/ads";
builder.Services.AddSingleton(new AdImageStorage(
    Path.GetFullPath(adsDirectory, builder.Environment.ContentRootPath)));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = PortalContract.AuthNames.AdminCookie;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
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
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.MapGet(PortalContract.Routes.AdImages + "/{file}", async (
    string file, ApplicationDbContext db, AdImageStorage storage, HttpContext http,
    CancellationToken cancellationToken) =>
{
    var contentType = await db.Advertisements.AsNoTracking()
        .Where(ad => ad.StoredFileName == file)
        .Select(ad => ad.ContentType)
        .SingleOrDefaultAsync(cancellationToken);
    if (contentType is not ("image/png" or "image/gif") ||
        !Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out _) ||
        file != Path.GetFileName(file))
    {
        return Results.NotFound();
    }

    var path = Path.Combine(storage.DirectoryPath, file);
    if (!File.Exists(path))
    {
        return Results.NotFound();
    }

    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return Results.File(path, contentType);
});

app.Run();
