using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Services;
using ImageMagick;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinalProjectCaptivePortalNabooTeam.Tests;

public sealed class AdvertisementUploadTests : IAsyncLifetime
{
    private readonly DirectoryInfo tempDirectory = Directory.CreateTempSubdirectory("portal-ads-");
    private readonly ApplicationDbContext db;
    private readonly AdvertisementService service;
    private readonly string adsPath;

    public AdvertisementUploadTests()
    {
        adsPath = Path.Combine(tempDirectory.FullName, "ads");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite($"Data Source={Path.Combine(tempDirectory.FullName, "test.db")};Pooling=False")
            .Options;
        db = new ApplicationDbContext(options);
        service = CreateService(adsPath);
    }

    public Task InitializeAsync() => db.Database.MigrateAsync();

    public async Task DisposeAsync()
    {
        await db.DisposeAsync();
        tempDirectory.Delete(recursive: true);
    }

    [Theory]
    [InlineData(true, "https://example.com/event")]
    [InlineData(false, " ")]
    public async Task UploadPersistsPngAndSelectedActivation(bool activateNow, string link)
    {
        var png = CreatePng();
        var result = await service.UploadAsync(new(" Campus Event ", link, png, activateNow));

        Assert.True(result.Success, result.Error);
        Assert.NotNull(result.Ad);
        var saved = await service.GetByIdAsync(result.Ad.Id);
        Assert.NotNull(saved);
        Assert.Equal("Campus Event", saved.Name);
        Assert.Equal("Campus Event", saved.AlternateText);
        Assert.Equal(activateNow, saved.IsActive);
        Assert.Equal(activateNow ? link : null, saved.LinkUrl);
        Assert.Equal("image/png", saved.ContentType);
        Assert.Equal(2, saved.Width);
        Assert.Equal(3, saved.Height);
        Assert.EndsWith(".png", saved.StoredFileName);
        Assert.Equal($"/uploads/ads/{saved.StoredFileName}", saved.ImageReference);
        var file = Assert.Single(Directory.GetFiles(adsPath));
        Assert.Equal(saved.StoredFileName, Path.GetFileName(file));
        Assert.Equal(png, await File.ReadAllBytesAsync(file));
        Assert.Equal(activateNow ? 2 : 1, (await service.GetActiveAsync()).Count);
    }

    [Fact]
    public async Task UploadKeepsAnimatedGifBytes()
    {
        using var frames = new MagickImageCollection();
        frames.Add(new MagickImage(MagickColors.Red, 2, 3));
        frames.Add(new MagickImage(MagickColors.Blue, 2, 3));
        var gif = frames.ToByteArray(MagickFormat.Gif);

        var result = await service.UploadAsync(new("Animated ad", null, gif, true));

        Assert.True(result.Success, result.Error);
        Assert.NotNull(result.Ad);
        Assert.Equal("image/gif", result.Ad.ContentType);
        Assert.Equal(gif, await File.ReadAllBytesAsync(Assert.Single(Directory.GetFiles(adsPath))));
    }

    [Fact]
    public async Task RejectsInvalidImagesAndLinksBeforeWriting()
    {
        var png = CreatePng();
        var invalidUploads = new AdUpload[]
        {
            new("Ad", null, [1, 2, 3], false),
            new("Ad", null, png[..33], false),
            new("Ad", "ftp://example.com", png, false),
            new("Ad", null, CreatePng(width: 4001), false),
            new("Ad", null, new byte[5 * 1024 * 1024 + 1], false)
        };

        foreach (var upload in invalidUploads)
        {
            Assert.False((await service.UploadAsync(upload)).Success);
        }

        Assert.False(Directory.Exists(adsPath));
        Assert.Equal("WTAMU Campus", Assert.Single(await service.GetAllAsync()).Name);
    }

    [Fact]
    public async Task FailedInsertRemovesFileAndAllowsRetry()
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectAd BEFORE INSERT ON Advertisements
            BEGIN SELECT RAISE(ABORT, 'Test insert failure'); END;
            """);
        var upload = new AdUpload("Ad", null, CreatePng(), false);

        var failed = await service.UploadAsync(upload);

        Assert.False(failed.Success);
        Assert.Empty(Directory.GetFiles(adsPath));
        Assert.Equal("WTAMU Campus", Assert.Single(await service.GetAllAsync()).Name);

        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectAd");
        var retry = await service.UploadAsync(upload);
        Assert.True(retry.Success, retry.Error);
        Assert.Single(Directory.GetFiles(adsPath));
        Assert.Equal(2, (await service.GetAllAsync()).Count);
    }

    [Fact]
    public async Task FailedStorageWriteDoesNotInsertAd()
    {
        await File.WriteAllTextAsync(adsPath, "A file occupies the storage directory path.");

        var result = await service.UploadAsync(new("Ad", null, CreatePng(), false));

        Assert.False(result.Success);
        Assert.Equal("WTAMU Campus", Assert.Single(await service.GetAllAsync()).Name);
        Assert.Equal("A file occupies the storage directory path.", await File.ReadAllTextAsync(adsPath));
    }

    [Fact]
    public async Task MigrationPreservesExistingImageReference()
    {
        await db.GetService<IMigrator>().MigrateAsync("20261202201558_InitialCreate");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Advertisements (Name, ImageReference, IsActive, CreatedAtUtc)
            VALUES ('Legacy ad', '/images/legacy.png', 1, '2026-12-03 00:00:00');
            """);

        await db.Database.MigrateAsync();

        var ad = Assert.Single(await service.GetActiveAsync(), ad => ad.Name == "Legacy ad");
        Assert.Equal("/images/legacy.png", ad.ImageReference);
        Assert.Null(ad.StoredFileName);
        Assert.Null(ad.LinkUrl);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeletedCampusAdStaysDeletedAfterRestart(bool keepAnotherAd)
    {
        var campus = Assert.Single(await service.GetActiveAsync());
        Assert.Equal("WTAMU Campus", campus.Name);
        if (keepAnotherAd)
        {
            await service.AddAsync("Other ad", "/images/other.png");
        }

        await DatabaseSeeder.SeedAsync(db);
        Assert.Single(await service.GetAllAsync(), ad => ad.Name == "WTAMU Campus");
        Assert.True(await service.DeleteAsync(campus.Id));

        await using var restarted = OpenExistingDatabase();
        await restarted.Database.MigrateAsync();
        await DatabaseSeeder.SeedAsync(restarted);
        Assert.Equal(keepAnotherAd ? new[] { "Other ad" } : [],
            await restarted.Advertisements.Select(ad => ad.Name).ToArrayAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartupPreservesExistingCampusState(bool campusExists)
    {
        // Emulate an already applied migration with either a customized campus ad or no campus ad.
        var campus = Assert.Single(await service.GetAllAsync());
        var other = await service.AddAsync("Existing ad", "/images/existing.png", isActive: false);
        if (campusExists)
        {
            await db.Advertisements.Where(ad => ad.Id == campus.Id).ExecuteUpdateAsync(change => change
                .SetProperty(ad => ad.IsActive, false)
                .SetProperty(ad => ad.Name, "Customized campus ad"));
        }
        else
        {
            await db.Advertisements.Where(ad => ad.Id == campus.Id).ExecuteDeleteAsync();
        }

        await using var restarted = OpenExistingDatabase();
        await restarted.Database.MigrateAsync();
        await DatabaseSeeder.SeedAsync(restarted);
        var ads = await restarted.Advertisements.ToListAsync();
        Assert.Equal(campusExists ? 2 : 1, ads.Count);
        Assert.Contains(ads, ad => ad.Id == other.Id && ad.Name == other.Name && !ad.IsActive);
        if (campusExists)
        {
            Assert.Contains(ads, ad => ad.Id == campus.Id && ad.Name == "Customized campus ad" &&
                ad.ImageReference == campus.ImageReference && !ad.IsActive);
        }
    }

    [Fact]
    public async Task DeletingUploadOwnerTransfersMetadataUntilLastReferenceIsRemoved()
    {
        var bytes = CreatePng();
        var upload = await service.UploadAsync(new("Owner", null, bytes, true));
        Assert.True(upload.Success, upload.Error);
        var owner = Assert.IsType<Models.Advertisement>(upload.Ad);
        var survivor = await service.AddAsync("Shared", owner.ImageReference + "?v=1", isActive: false);
        var file = Path.Combine(adsPath, owner.StoredFileName!);

        Assert.True(await service.DeleteAsync(owner.Id));
        Assert.False(await service.DeleteAsync(owner.Id));
        Assert.Null(await service.GetByIdAsync(owner.Id));
        var saved = await service.GetByIdAsync(survivor.Id);
        Assert.NotNull(saved);
        Assert.False(saved.IsActive);
        Assert.Equal(survivor.ImageReference, saved.ImageReference);
        Assert.Equal(owner.StoredFileName, saved.StoredFileName);
        Assert.Equal(owner.ContentType, saved.ContentType);
        Assert.Equal(owner.Width, saved.Width);
        Assert.Equal(owner.Height, saved.Height);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(file));

        Assert.True(await service.DeleteAsync(survivor.Id));
        Assert.False(File.Exists(file));
    }

    [Fact]
    public async Task FailedMetadataTransferRollsBackDeletionAndKeepsUpload()
    {
        var bytes = CreatePng();
        var upload = await service.UploadAsync(new("Owner", null, bytes, true));
        Assert.True(upload.Success, upload.Error);
        var owner = Assert.IsType<Models.Advertisement>(upload.Ad);
        var survivor = await service.AddAsync("Shared", owner.ImageReference);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectTransfer BEFORE UPDATE OF StoredFileName ON Advertisements
            BEGIN SELECT RAISE(ABORT, 'Test transfer failure'); END;
            """);

        await Assert.ThrowsAsync<DbUpdateException>(() => service.DeleteAsync(owner.Id));

        await using var restarted = OpenExistingDatabase();
        Assert.Equal(owner.StoredFileName, (await restarted.Advertisements.FindAsync(owner.Id))!.StoredFileName);
        Assert.Null((await restarted.Advertisements.FindAsync(survivor.Id))!.StoredFileName);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(adsPath, owner.StoredFileName!)));
    }

    private ApplicationDbContext OpenExistingDatabase() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(db.Database.GetConnectionString())
            .Options);

    private AdvertisementService CreateService(string directory) =>
        new(db, new AdImageStorage(directory), NullLogger<AdvertisementService>.Instance);

    private static byte[] CreatePng(uint width = 2)
    {
        using var image = new MagickImage(MagickColors.Maroon, width, 3);
        return image.ToByteArray(MagickFormat.Png);
    }
}
