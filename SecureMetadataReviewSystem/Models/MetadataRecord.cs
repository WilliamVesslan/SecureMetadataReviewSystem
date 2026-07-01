namespace SecureMetadataReviewSystem.Models;

public class MetadataRecord
{
    public int Id { get; set; }

    public string RawText { get; set; } = string.Empty;

    public string Status { get; set; } = "Draft";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string CreatedBy { get; set; } = "system";

    public bool IsDeleted { get; set; } = false;

    public DateTime? DeletedAt { get; set; }

    public bool HasSuspiciousInstruction { get; set; } = false;

    public bool SecurityReviewed { get; set; } = false;

    public string? SecurityReviewedBy { get; set; }

    public DateTime? SecurityReviewedAt { get; set; }

    public List<MetadataField> Fields { get; set; } = new();

    public List<AuditLog> AuditLogs { get; set; } = new();
}