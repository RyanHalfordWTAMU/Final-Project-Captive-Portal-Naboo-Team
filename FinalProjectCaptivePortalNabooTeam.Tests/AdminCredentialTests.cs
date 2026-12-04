using FinalProjectCaptivePortalNabooTeam.Data;
using FinalProjectCaptivePortalNabooTeam.Models;
using FinalProjectCaptivePortalNabooTeam.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinalProjectCaptivePortalNabooTeam.Tests;

public sealed class AdminCredentialTests
{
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
        new(db, new PasswordHasher<AdminAccount>());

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
