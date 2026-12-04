namespace FinalProjectCaptivePortalNabooTeam.Models;

public sealed class Advertisement
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageReference { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public string? StoredFileName { get; set; }
    public string? ContentType { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string? Description { get; set; }
    public string? AlternateText { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
