using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed class AdminCredentialService(
    ApplicationDbContext db,
    IPasswordHasher<AdminAccount> passwordHasher) : IAdminCredentialService
{
    public async Task SeedConfiguredAdminAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        username = NormalizeUsername(username);
        if (username.Length is 0 or > 100)
        {
            throw new ArgumentException("Admin username must be between 1 and 100 characters.", nameof(username));
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
        {
            throw new ArgumentException("Admin password must be at least 12 characters.", nameof(password));
        }

        if (await db.AdminAccounts.AnyAsync(cancellationToken))
        {
            return;
        }

        var account = new AdminAccount { Username = username };
        account.PasswordHash = passwordHasher.HashPassword(account, password);
        db.AdminAccounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> VerifyAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return false;
        }

        var normalizedUsername = NormalizeUsername(username);
        var account = await db.AdminAccounts.SingleOrDefaultAsync(
            item => item.Username == normalizedUsername,
            cancellationToken);
        if (account is null)
        {
            return false;
        }

        var result = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            return false;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.PasswordHash = passwordHasher.HashPassword(account, password);
            await db.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    private static string NormalizeUsername(string username) =>
        username.Trim().ToLowerInvariant();
}
