using FinalProjectCaptivePortalNabooTeam.Models;

namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed record AdUpload(string Title, string? LinkUrl, byte[] Content, bool ActivateNow);

public sealed record AdUploadResult(bool Success, Advertisement? Ad = null, string? Error = null);
