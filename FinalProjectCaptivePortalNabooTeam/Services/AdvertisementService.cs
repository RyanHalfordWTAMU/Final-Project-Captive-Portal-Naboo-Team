using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed class AdvertisementService(ApplicationDbContext db) : IAdvertisementService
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
