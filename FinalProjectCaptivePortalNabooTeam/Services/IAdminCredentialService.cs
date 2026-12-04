namespace FinalProjectCaptivePortalNabooTeam.Services;

public interface IAdminCredentialService
{
    Task SeedConfiguredAdminAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);

    Task<bool> VerifyAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);
}
