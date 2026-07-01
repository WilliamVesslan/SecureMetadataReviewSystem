using System.Text.Json.Serialization;

namespace SecureMetadataReviewSystem.Models;

public class MetadataField
{
    public int Id { get; set; }

    public int MetadataRecordId { get; set; }

    public string FieldName { get; set; } = string.Empty;

    public string SuggestedValue { get; set; } = string.Empty;

    public string FinalValue { get; set; } = string.Empty;

    public double Confidence { get; set; }

    public string ReviewStatus { get; set; } = "Pending";

    [JsonIgnore]
    public MetadataRecord MetadataRecord { get; set; } = null!;
}