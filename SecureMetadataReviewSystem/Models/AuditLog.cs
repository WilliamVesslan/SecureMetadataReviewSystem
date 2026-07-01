using System.Text.Json.Serialization;

namespace SecureMetadataReviewSystem.Models;

public class AuditLog
{
    public int Id { get; set; }

    public int MetadataRecordId { get; set; }

    public string UserId { get; set; } = "system";

    public string Action { get; set; } = string.Empty;

    public string FieldName { get; set; } = string.Empty;

    public string OldValue { get; set; } = string.Empty;

    public string NewValue { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public MetadataRecord MetadataRecord { get; set; } = null!;
}