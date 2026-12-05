using FinalProjectCaptivePortalNabooTeam.Contracts;
using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed class AdminCredentialService(
    ApplicationDbContext db,
    IPasswordHasher<AdminAccount> passwordHasher,
    TimeProvider clock) : IAdminCredentialService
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

        var entry = db.Entry(account);
        while (entry.State != EntityState.Detached)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            if (account.LockoutEndUtc > now)
            {
                return false;
            }

            if (account.LockoutEndUtc.HasValue)
            {
                account.FailedLoginCount = 0;
                account.LockoutEndUtc = null;
            }

            var result = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
            {
                account.FailedLoginCount++;
                if (account.FailedLoginCount >= PortalContract.LoginLimits.MaxFailedLogins)
                {
                    account.LockoutEndUtc = now.AddMinutes(PortalContract.LoginLimits.LockoutMinutes);
                }
            }
            else
            {
                account.FailedLoginCount = 0;
                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    account.PasswordHash = passwordHasher.HashPassword(account, password);
                }
            }

            // Check concurrency even when a successful login leaves the count at zero.
            entry.Property(item => item.FailedLoginCount).IsModified = true;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return result != PasswordVerificationResult.Failed;
            }
            catch (DbUpdateConcurrencyException exception)
                when (exception.Entries.All(conflict => ReferenceEquals(conflict.Entity, account)))
            {
                await entry.ReloadAsync(cancellationToken);
            }
        }

        return false;
    }

    private static string NormalizeUsername(string username) =>
        username.Trim().ToLowerInvariant();
}
