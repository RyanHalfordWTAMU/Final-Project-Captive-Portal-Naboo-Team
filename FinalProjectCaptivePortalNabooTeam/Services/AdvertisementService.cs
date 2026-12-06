using FinalProjectCaptivePortalNabooTeam.Contracts;
using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed class AdvertisementService(
    ApplicationDbContext db,
    AdImageStorage storage,
    ILogger<AdvertisementService> logger) : IAdvertisementService
{
    public async Task<IReadOnlyList<Advertisement>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        return await db.Advertisements
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Advertisement>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await db.Advertisements
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<(int Active, int Inactive)> GetCountsAsync(
        CancellationToken cancellationToken = default)
    {
        var counts = await db.Advertisements
            .GroupBy(ad => ad.IsActive)
            .Select(group => new { IsActive = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.IsActive, group => group.Count, cancellationToken);

        return (counts.GetValueOrDefault(true), counts.GetValueOrDefault(false));
    }

    public Task<Advertisement?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Advertisements.AsNoTracking().SingleOrDefaultAsync(ad => ad.Id == id, cancellationToken);

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var advertisement = await db.Advertisements.SingleOrDefaultAsync(ad => ad.Id == id, cancellationToken);
        if (advertisement is null)
        {
            return false;
        }

        var fileName = advertisement.StoredFileName;
        Advertisement? survivor = null;
        if (fileName is not null && fileName == Path.GetFileName(fileName) &&
            Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _))
        {
            var references = await db.Advertisements
                .Where(ad => ad.Id != id)
                .OrderBy(ad => ad.Id)
                .ToListAsync(cancellationToken);
            survivor = references.FirstOrDefault(ad => ReferencesUpload(ad.ImageReference, fileName));
        }
        else
        {
            fileName = null;
        }

        db.Advertisements.Remove(advertisement);
        // Release the unique filename before assigning it to the surviving ad.
        await db.SaveChangesAsync(cancellationToken);
        if (survivor is not null)
        {
            survivor.StoredFileName = fileName;
            survivor.ContentType = advertisement.ContentType;
            survivor.Width = advertisement.Width;
            survivor.Height = advertisement.Height;
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        if (fileName is not null && survivor is null)
        {
            DeleteUploadFile(Path.Combine(storage.DirectoryPath, fileName));
        }

        return true;
    }

    private static bool ReferencesUpload(string imageReference, string fileName)
    {
        // Resolve the URL as the guest page does, and compare only the image route and filename.
        if (!Uri.TryCreate(new Uri("https://portal.invalid/"), imageReference, out var uri))
        {
            return false;
        }

        var path = Uri.UnescapeDataString(uri.AbsolutePath).TrimEnd('/');
        var prefix = PortalContract.Routes.AdImages + "/";
        return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
            path.AsSpan(prefix.Length).SequenceEqual(fileName);
    }

    public async Task<AdUploadResult> UploadAsync(
        AdUpload upload, CancellationToken cancellationToken = default)
    {
        var title = upload.Title.Trim();
        var link = string.IsNullOrWhiteSpace(upload.LinkUrl) ? null : upload.LinkUrl.Trim();
        if (title.Length is 0 or > PortalContract.AdUploadRules.MaxTitleLength)
        {
            return new(false, Error: "Enter a title of 100 characters or fewer.");
        }

        if (link?.Length > PortalContract.AdUploadRules.MaxLinkLength ||
            !PortalContract.AdUploadRules.IsValidLink(link))
        {
            return new(false, Error: "Enter an absolute HTTP or HTTPS URL of 500 characters or fewer.");
        }

        if (upload.Content.Length is 0 or > PortalContract.AdUploadRules.MaxAdBytes)
        {
            return new(false, Error: "Choose a non-empty image up to 5 MB.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var image = AdImageInspector.Inspect(upload.Content);
        if (image is null)
        {
            return new(false, Error: "Choose a valid PNG or GIF up to 4000 × 4000 pixels. Complex animations may exceed decoding limits.");
        }

        var fileName = $"{Guid.NewGuid():N}{image.Extension}";
        var finalPath = Path.Combine(storage.DirectoryPath, fileName);
        var stagedPath = finalPath + ".tmp";
        var advertisement = new Advertisement
        {
            Name = title,
            AlternateText = title,
            ImageReference = $"{PortalContract.Routes.AdImages}/{fileName}",
            LinkUrl = link,
            StoredFileName = fileName,
            ContentType = image.ContentType,
            Width = image.Width,
            Height = image.Height,
            IsActive = upload.ActivateNow
        };

        try
        {
            Directory.CreateDirectory(storage.DirectoryPath);
            await File.WriteAllBytesAsync(stagedPath, upload.Content, cancellationToken);
            File.Move(stagedPath, finalPath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "Could not store advertisement image {FileName}.", fileName);
            return new(false, Error: "The image could not be stored. Try again.");
        }
        finally
        {
            DeleteUploadFile(stagedPath);
        }

        try
        {
            db.Advertisements.Add(advertisement);
            await db.SaveChangesAsync(cancellationToken);
            return new(true, advertisement);
        }
        catch (Exception error)
        {
            db.Entry(advertisement).State = EntityState.Detached;
            // A failed or canceled save can leave its commit outcome uncertain.
            var persisted = await CheckUploadCommitAsync(fileName);
            if (persisted is not null)
            {
                return new(true, persisted);
            }

            DeleteUploadFile(finalPath);
            if (error is not DbUpdateException)
            {
                throw;
            }

            logger.LogError(error, "Could not save advertisement for {FileName}.", fileName);
            return new(false, Error: "The advertisement could not be saved. Try again.");
        }
    }

    private async Task<Advertisement?> CheckUploadCommitAsync(string fileName)
    {
        try
        {
            return await db.Advertisements.AsNoTracking()
                .SingleOrDefaultAsync(ad => ad.StoredFileName == fileName, CancellationToken.None);
        }
        catch (Exception error)
        {
            // Preserve the file if the database cannot confirm whether it has a matching row.
            logger.LogError(error, "Could not confirm the database outcome for advertisement image {FileName}.", fileName);
            throw;
        }
    }

    private void DeleteUploadFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "Could not clean up advertisement image {Path}.", path);
        }
    }

    public async Task<Advertisement> AddAsync(
        string name,
        string imageReference,
        string? description = null,
        string? alternateText = null,
        bool isActive = true,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Advertisement name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(imageReference))
        {
            throw new ArgumentException("Advertisement image reference is required.", nameof(imageReference));
        }

        var advertisement = new Advertisement
        {
            Name = name.Trim(),
            ImageReference = imageReference.Trim(),
            Description = description?.Trim(),
            AlternateText = string.IsNullOrWhiteSpace(alternateText)
                ? name.Trim()
                : alternateText.Trim(),
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Advertisements.Add(advertisement);
        await db.SaveChangesAsync(cancellationToken);
        return advertisement;
    }

    public async Task<bool> SetActiveAsync(
        int id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var advertisement = await db.Advertisements.FindAsync([id], cancellationToken);
        if (advertisement is null)
        {
            return false;
        }

        advertisement.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
