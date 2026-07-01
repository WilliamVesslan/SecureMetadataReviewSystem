using System.Text.RegularExpressions;
using SecureMetadataReviewSystem.Models;

namespace SecureMetadataReviewSystem.Services;

public class MetadataExtractionService
{
    public List<MetadataField> ExtractFields(string rawText)
    {
        var fields = new List<MetadataField>();

        var lines = rawText
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        var creator = ExtractCreator(lines);
        if (!string.IsNullOrWhiteSpace(creator))
        {
            fields.Add(CreateField("Creator", creator, 0.75));
        }

        var title = ExtractTitle(lines);
        if (!string.IsNullOrWhiteSpace(title))
        {
            fields.Add(CreateField("Title", title, 0.80));
        }

        var year = ExtractYear(rawText);
        if (!string.IsNullOrWhiteSpace(year))
        {
            fields.Add(CreateField("Year", year, 0.90));
        }

        var place = ExtractPlace(rawText);
        if (!string.IsNullOrWhiteSpace(place))
        {
            fields.Add(CreateField("Place", place, 0.65));
        }

        var publisher = ExtractPublisher(rawText);
        if (!string.IsNullOrWhiteSpace(publisher))
        {
            fields.Add(CreateField("Publisher", publisher, 0.65));
        }

        return fields;
    }

    private MetadataField CreateField(string fieldName, string value, double confidence)
    {
        return new MetadataField
        {
            FieldName = fieldName,
            SuggestedValue = value,
            FinalValue = value,
            Confidence = confidence,
            ReviewStatus = "Pending"
        };
    }

    private string? ExtractCreator(List<string> lines)
    {
        if (lines.Count == 0)
        {
            return null;
        }

        var firstLine = lines[0];

        // Exempel: "Strindberg, August" -> "August Strindberg"
        if (firstLine.Contains(',') && !firstLine.Contains('.'))
        {
            var parts = firstLine.Split(',', 2);
            var lastName = parts[0].Trim();
            var firstName = parts[1].Trim();

            if (!string.IsNullOrWhiteSpace(firstName) &&
                !string.IsNullOrWhiteSpace(lastName))
            {
                return $"{firstName} {lastName}";
            }
        }

        // Exempel: "August Strindberg. Röda rummet. Stockholm: Norstedts, 1879."
        var match = Regex.Match(
            firstLine,
            @"^\s*([A-ZÅÄÖ][a-zåäö]+(?:\s+[A-ZÅÄÖ][a-zåäö]+)+)\.");

        return match.Success
            ? match.Groups[1].Value.Trim()
            : null;
    }

    private string? ExtractTitle(List<string> lines)
    {
        if (lines.Count == 0)
        {
            return null;
        }

        // Format: "Strindberg, August" på första raden,
        // titel på andra raden.
        if (lines[0].Contains(',') && lines.Count > 1)
        {
            var titleLine = lines[1];

            var dotIndex = titleLine.IndexOf('.');
            if (dotIndex > 0)
            {
                return titleLine[..dotIndex].Trim();
            }

            return titleLine.Trim();
        }

        // Format: "August Strindberg. Röda rummet. Stockholm: Norstedts, 1879."
        var firstLine = lines[0];
        var firstDotIndex = firstLine.IndexOf('.');

        if (firstDotIndex >= 0)
        {
            var remainingText = firstLine[(firstDotIndex + 1)..].Trim();
            var secondDotIndex = remainingText.IndexOf('.');

            if (secondDotIndex > 0)
            {
                return remainingText[..secondDotIndex].Trim();
            }
        }

        return firstLine.Trim();
    }

    private string? ExtractYear(string rawText)
    {
        var match = Regex.Match(rawText, @"\b(1[5-9]\d{2}|20\d{2})\b");

        return match.Success ? match.Value : null;
    }

    private string? ExtractPlace(string rawText)
    {
        // Exempel: "August Strindberg. Röda rummet. Stockholm: Norstedts, 1879."
        // Tar texten efter sista punkt före kolon.
        var match = Regex.Match(rawText, @"\.\s*([^.\n:]+):");

        return match.Success
            ? match.Groups[1].Value.Trim()
            : null;
    }

    private string? ExtractPublisher(string rawText)
    {
        // Enkel regel: text efter kolon och före årtal.
        // Exempel: ": Albert Bonniers förlag, 1879"
        var match = Regex.Match(rawText, @":\s*(.*?)(?:,\s*)?(1[5-9]\d{2}|20\d{2})");

        return match.Success ? match.Groups[1].Value.Trim().TrimEnd(',') : null;
    }
}