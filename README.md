# WTAMU Captive Portal Data Layer

This project provides the shared SQLite and EF Core data layer for the guest portal and administrative dashboard.

## Database

- SQLite database file: `captive-portal.db`
- EF Core context: `ApplicationDbContext`
- Initial migration: `Migrations/`
- Startup applies migrations automatically and seeds one demonstration advertisement and one demonstration guest submission.

## Shared Services

- `IGuestSubmissionService` / `GuestSubmissionService`
- `IAdvertisementService` / `AdvertisementService`

Both Razor Pages and future Admin pages should resolve these services through dependency injection.

## Service Use

Guest submissions require:
- A non-empty email address no longer than 320 characters
- Accepted acceptable-use terms
- Separate optional recruitment-marketing consent

The shared submission service exposes export-ready records through `GetExportRecordsAsync()`. CSV or Excel generation remains a dependency for the Admin Dashboard.

Active advertisements are exposed through `GetActiveAsync()`. The service returns all active advertisements in reverse creation-time order; product-owner selection behavior is not assumed.

## Administrative Authorization

Submission retrieval, export, and advertisement administration must be protected by the team's existing administrator authorization system. The data services intentionally do not grant or imply authorization.

The admin sign-in uses one preconfigured admin account; public account registration is intentionally not available. Configure both credentials with .NET User Secrets before starting the application:

```powershell
dotnet user-secrets set "Admin:Username" "portal-admin" --project .\FinalProjectCaptivePortalNabooTeam\FinalProjectCaptivePortalNabooTeam.csproj
dotnet user-secrets set "Admin:Password" "<choose-a-password-of-at-least-12-characters>" --project .\FinalProjectCaptivePortalNabooTeam\FinalProjectCaptivePortalNabooTeam.csproj
```

On startup, if no admin account exists yet, the configured username and a framework-generated password hash are saved in the SQLite database. The password itself is not stored. These credentials seed the account once; changing the secrets after an account has been saved does not overwrite that account. Set the credentials in the deployment environment in production, and keep the SQLite database persistent. If no admin account has been seeded and credentials are omitted, guest functionality remains available but admin sign-in cannot succeed.

## Database Commands

```powershell
dotnet ef migrations add <MigrationName> --project .\FinalProjectCaptivePortalNabooTeam\FinalProjectCaptivePortalNabooTeam.csproj
dotnet ef database update --project .\FinalProjectCaptivePortalNabooTeam\FinalProjectCaptivePortalNabooTeam.csproj
```
