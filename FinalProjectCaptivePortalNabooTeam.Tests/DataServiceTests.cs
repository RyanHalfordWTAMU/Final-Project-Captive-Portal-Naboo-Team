using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinalProjectCaptivePortalNabooTeam.Tests;

public sealed class DataServiceTests
{
    [Fact]
    public async Task GuestSubmissionRejectsMissingAndInvalidEmail()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var service = new GuestSubmissionService(db);

        var missing = await service.AddAsync("", true);
        var invalid = await service.AddAsync("not-an-email", true);

        Assert.False(missing.Succeeded);
        Assert.False(invalid.Succeeded);
        Assert.Equal(0, await db.GuestSubmissions.CountAsync());
    }

    [Fact]
    public async Task GuestSubmissionPersistsAndCanBeRetrievedByExportService()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var service = new GuestSubmissionService(db);

        var result = await service.AddAsync(
            "visitor@wtamu.edu",
            termsAccepted: true,
            recruitmentMarketingConsent: false);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.SubmissionId);

        var records = await service.GetExportRecordsAsync();
        Assert.Single(records);
        Assert.Equal("visitor@wtamu.edu", records[0].Email);
        Assert.True(records[0].TermsAccepted);
        Assert.False(records[0].RecruitmentMarketingConsent);
    }

    [Fact]
    public async Task AdvertisementCanBeDisabledAndHiddenFromActiveQuery()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var service = new AdvertisementService(db, new AdImageStorage(Path.GetTempPath()),
            NullLogger<AdvertisementService>.Instance);

        var advertisement = await service.AddAsync(
            "Campus Event",
            "/images/campus-event.png",
            isActive: true);

        Assert.Single(await service.GetActiveAsync());

        Assert.True(await service.SetActiveAsync(advertisement.Id, false));
        Assert.Empty(await service.GetActiveAsync());
        Assert.Single(await service.GetAllAsync());
    }

    [Fact]
    public async Task DatabaseSeederAddsMissingBundledAdvertisementWithoutReplacingExistingAds()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var service = new AdvertisementService(db, new AdImageStorage(Path.GetTempPath()),
            NullLogger<AdvertisementService>.Instance);
        await service.AddAsync("Uploaded ad", "/uploads/ads/uploaded-ad.png");

        await DatabaseSeeder.SeedAsync(db);
        await DatabaseSeeder.SeedAsync(db);

        var advertisements = await service.GetAllAsync();
        Assert.Equal(2, advertisements.Count);
        Assert.Contains(advertisements, ad => ad.Name == "Uploaded ad");
        Assert.Contains(advertisements, ad =>
            ad.Name == "WTAMU Campus" &&
            ad.ImageReference == "/images/WTAMU-Campus.png");
    }

    [Fact]
    public async Task SubmissionPersistsAcrossDatabaseContextRestarts()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"captive-portal-{Guid.NewGuid():N}.db");

        try
        {
            await using (var connection = new SqliteConnection($"Data Source={databasePath}"))
            {
                await connection.OpenAsync();
                await using var db = await CreateContextAsync(connection);
                var service = new GuestSubmissionService(db);
                Assert.True((await service.AddAsync("persisted@wtamu.edu", true)).Succeeded);
            }

            await using (var connection = new SqliteConnection($"Data Source={databasePath}"))
            {
                await connection.OpenAsync();
                await using var db = await CreateContextAsync(connection);
                var service = new GuestSubmissionService(db);

                var records = await service.GetAllAsync();
                Assert.Single(records);
                Assert.Equal("persisted@wtamu.edu", records[0].Email);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    private static SqliteConnection OpenInMemoryConnection()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        return connection;
    }

    private static async Task<ApplicationDbContext> CreateContextAsync(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }
}
