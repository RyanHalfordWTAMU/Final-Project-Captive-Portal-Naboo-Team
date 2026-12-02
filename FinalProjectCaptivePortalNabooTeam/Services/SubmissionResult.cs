namespace FinalProjectCaptivePortalNabooTeam.Services;

public sealed record SubmissionResult(bool Succeeded, string Message, int? SubmissionId = null);
