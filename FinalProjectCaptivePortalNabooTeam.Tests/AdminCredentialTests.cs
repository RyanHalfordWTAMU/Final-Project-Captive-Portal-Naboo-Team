using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Models;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FinalProjectCaptivePortalNabooTeam.Tests;

public sealed class AdminCredentialTests
{
    private const string Username = "local-admin";
    private const string Password = "LocalAdmin!Test2026";
    private const string WrongPassword = "incorrect-password";

    [Fact]
    public async Task ExistingAdminCanSignInAfterLockoutMigration()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = CreateContext(connection);
        await db.GetService<IMigrator>().MigrateAsync("20261204024009_AddAdminAccounts");
        var hasher = new PasswordHasher<AdminAccount>();
        var hash = hasher.HashPassword(new AdminAccount { Username = Username }, Password);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO AdminAccounts (Username, PasswordHash) VALUES ({Username}, {hash})");

        await db.Database.MigrateAsync();

        await AssertStateAsync(connection, 0, null);
        Assert.True(await CreateService(db).VerifyAsync(Username, Password));
    }

    [Fact]
    public async Task LockoutPersistsAndExpiresAndSuccessfulLoginResetsFailures()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var clock = new TestClock();
        var service = new AdminCredentialService(db, new PasswordHasher<AdminAccount>(), clock);
        await service.SeedConfiguredAdminAsync(Username, Password);

        for (var count = 1; count <= 5; count++)
        {
            Assert.False(await service.VerifyAsync(Username, WrongPassword));
            await AssertStateAsync(connection, count,
                count == 5 ? clock.Now.UtcDateTime.AddMinutes(15) : null);
        }

        var expiry = clock.Now.AddMinutes(15);
        clock.Now = expiry.AddTicks(-1);
        Assert.False(await service.VerifyAsync(Username, Password));
        await AssertStateAsync(connection, 5, expiry.UtcDateTime);

        clock.Now = expiry;
        Assert.False(await service.VerifyAsync(Username, WrongPassword));
        await AssertStateAsync(connection, 1, null);
        Assert.True(await service.VerifyAsync(Username, Password));
        await AssertStateAsync(connection, 0, null);
    }

    [Fact]
    public async Task OverlappingFailuresBothCountTowardLockout()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        await using var otherDb = CreateContext(connection);
        var clock = new TestClock();
        var otherService = new AdminCredentialService(otherDb, new PasswordHasher<AdminAccount>(), clock);
        await otherService.SeedConfiguredAdminAsync(Username, Password);

        for (var count = 0; count < 3; count++)
        {
            Assert.False(await otherService.VerifyAsync(Username, WrongPassword));
        }

        // Commit another failure after the first request reads the account, before it saves.
        var hasher = new InterleavingHasher(() =>
            Assert.False(otherService.VerifyAsync(Username, WrongPassword).GetAwaiter().GetResult()));
        var service = new AdminCredentialService(db, hasher, clock);
        Assert.False(await service.VerifyAsync(Username, WrongPassword));

        await AssertStateAsync(connection, 5, clock.Now.UtcDateTime.AddMinutes(15));
    }

    [Fact]
    public async Task ConfiguredAdminIsSavedAsHashAndCredentialsCanBeVerified()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var service = CreateService(db);
        const string password = "BuffaloPortal!Test2026";

        await service.SeedConfiguredAdminAsync(" Portal-Admin ", password);

        var account = await db.AdminAccounts.SingleAsync();
        Assert.Equal("portal-admin", account.Username);
        Assert.NotEqual(password, account.PasswordHash);
        Assert.True(await service.VerifyAsync("PORTAL-ADMIN", password));
        Assert.False(await service.VerifyAsync("portal-admin", "incorrect-password"));
        Assert.False(await service.VerifyAsync("unknown-admin", password));
    }

    [Fact]
    public async Task ConfiguredAdminIsSeededOnlyOnce()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var service = CreateService(db);

        await service.SeedConfiguredAdminAsync("first-admin", "FirstPassword!2026");
        await service.SeedConfiguredAdminAsync("second-admin", "SecondPassword!2026");

        Assert.Single(await db.AdminAccounts.ToListAsync());
        Assert.True(await service.VerifyAsync("first-admin", "FirstPassword!2026"));
        Assert.False(await service.VerifyAsync("second-admin", "SecondPassword!2026"));
    }

    [Fact]
    public async Task ConfiguredAdminRequiresAStrongEnoughPassword()
    {
        await using var connection = OpenInMemoryConnection();
        await using var db = await CreateContextAsync(connection);
        var service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SeedConfiguredAdminAsync("portal-admin", "short"));

        Assert.Empty(await db.AdminAccounts.ToListAsync());
    }

    private static AdminCredentialService CreateService(ApplicationDbContext db) =>
        new(db, new PasswordHasher<AdminAccount>(), TimeProvider.System);

    private static SqliteConnection OpenInMemoryConnection()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        return connection;
    }

    private static async Task<ApplicationDbContext> CreateContextAsync(SqliteConnection connection)
    {
        var db = CreateContext(connection);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static ApplicationDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task AssertStateAsync(SqliteConnection connection, int count, DateTime? expiry)
    {
        await using var db = CreateContext(connection);
        var account = await db.AdminAccounts.SingleAsync();
        Assert.Equal(count, account.FailedLoginCount);
        Assert.Equal(expiry, account.LockoutEndUtc);
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class InterleavingHasher(Action beforeFirstVerification) : PasswordHasher<AdminAccount>
    {
        private Action? _beforeVerification = beforeFirstVerification;

        public override PasswordVerificationResult VerifyHashedPassword(
            AdminAccount user, string hashedPassword, string providedPassword)
        {
            Interlocked.Exchange(ref _beforeVerification, null)?.Invoke();
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }
}
