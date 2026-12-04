using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.EntityFrameworkCore;
using FinalProjectCaptivePortalNabooTeam.Contracts;
using Microsoft.AspNetCore.Authentication.Cookies;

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
var adsDirectory = builder.Configuration["Storage:AdsPath"] ?? "App_Data/ads";
builder.Services.AddSingleton(new AdImageStorage(
    Path.GetFullPath(adsDirectory, builder.Environment.ContentRootPath)));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = PortalContract.AuthNames.AdminCookie;
        options.LoginPath = PortalContract.Routes.AdminLogin;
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
