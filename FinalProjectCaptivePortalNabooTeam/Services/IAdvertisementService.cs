using FinalProjectCaptivePortalNabooTeam.Models;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public interface IAdvertisementService
{
    Task<IReadOnlyList<Advertisement>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Advertisement>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(int Active, int Inactive)> GetCountsAsync(CancellationToken cancellationToken = default);
    Task<Advertisement?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<AdUploadResult> UploadAsync(AdUpload upload, CancellationToken cancellationToken = default);
    Task<Advertisement> AddAsync(
        string name,
        string imageReference,
        string? description = null,
        string? alternateText = null,
        bool isActive = true,
        CancellationToken cancellationToken = default);
    Task<bool> SetActiveAsync(
        int id,
        bool isActive,
        CancellationToken cancellationToken = default);
}
