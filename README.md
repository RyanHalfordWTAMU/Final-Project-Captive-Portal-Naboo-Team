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

## Database Commands

```powershell
dotnet ef migrations add <MigrationName> --project .\FinalProjectCaptivePortalNabooTeam\FinalProjectCaptivePortalNabooTeam.csproj
dotnet ef database update --project .\FinalProjectCaptivePortalNabooTeam\FinalProjectCaptivePortalNabooTeam.csproj
```
