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
        Assert.Equal(activateNow ? 1 : 0, (await service.GetActiveAsync()).Count);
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
        Assert.Empty(await service.GetAllAsync());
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
        Assert.Empty(await service.GetAllAsync());

        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectAd");
        var retry = await service.UploadAsync(upload);
        Assert.True(retry.Success, retry.Error);
        Assert.Single(Directory.GetFiles(adsPath));
        Assert.Single(await service.GetAllAsync());
    }

    [Fact]
    public async Task FailedStorageWriteDoesNotInsertAd()
    {
        await File.WriteAllTextAsync(adsPath, "A file occupies the storage directory path.");

        var result = await service.UploadAsync(new("Ad", null, CreatePng(), false));

        Assert.False(result.Success);
        Assert.Empty(await service.GetAllAsync());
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

        var ad = Assert.Single(await service.GetActiveAsync());
        Assert.Equal("/images/legacy.png", ad.ImageReference);
        Assert.Null(ad.StoredFileName);
        Assert.Null(ad.LinkUrl);
    }

    private AdvertisementService CreateService(string directory) =>
        new(db, new AdImageStorage(directory), NullLogger<AdvertisementService>.Instance);

    private static byte[] CreatePng(uint width = 2)
    {
        using var image = new MagickImage(MagickColors.Maroon, width, 3);
        return image.ToByteArray(MagickFormat.Png);
    }
}
