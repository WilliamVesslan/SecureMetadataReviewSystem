using SecureMetadataReviewSystem.Services;

namespace SecureMetadataReviewSystem.Tests;

public class MetadataExtractionServiceTests
{
    [Fact]
    public void ExtractFields_ExtractsExpectedMetadata_FromBibliographicText()
    {
        var service = new MetadataExtractionService();

        var fields = service.ExtractFields(
            "Strindberg, August\nRöda rummet. Stockholm: Albert Bonniers förlag, 1879."
        );

        Assert.Contains(fields, field =>
            field.FieldName == "Creator" &&
            field.SuggestedValue == "August Strindberg");

        Assert.Contains(fields, field =>
            field.FieldName == "Title" &&
            field.SuggestedValue == "Röda rummet");

        Assert.Contains(fields, field =>
            field.FieldName == "Year" &&
            field.SuggestedValue == "1879");

        Assert.Contains(fields, field =>
            field.FieldName == "Place" &&
            field.SuggestedValue == "Stockholm");

        Assert.Contains(fields, field =>
            field.FieldName == "Publisher" &&
            field.SuggestedValue == "Albert Bonniers förlag");
    }
    [Fact]
    public void ExtractFields_ExtractsExpectedMetadata_FromSingleLineBibliographicText()
    {
        var service = new MetadataExtractionService();

        var fields = service.ExtractFields(
            "August Strindberg. Röda rummet. Stockholm: Norstedts, 1879."
        );

        Assert.Contains(fields, field =>
            field.FieldName == "Creator" &&
            field.SuggestedValue == "August Strindberg");

        Assert.Contains(fields, field =>
            field.FieldName == "Title" &&
            field.SuggestedValue == "Röda rummet");

        Assert.Contains(fields, field =>
            field.FieldName == "Year" &&
            field.SuggestedValue == "1879");

        Assert.Contains(fields, field =>
            field.FieldName == "Place" &&
            field.SuggestedValue == "Stockholm");

        Assert.Contains(fields, field =>
            field.FieldName == "Publisher" &&
            field.SuggestedValue == "Norstedts");
    }
}